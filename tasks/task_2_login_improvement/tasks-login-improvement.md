# Tasks: Login Improvement — Self-Managed Credentials

## Task Overview

| Task | Title | Est. | Dependencies |
|------|-------|------|-------------|
| 1 | Add JwtOption and configuration | 0.5d | None |
| 2 | Add UserCredential domain entity | 0.5d | None |
| 3 | Add EF configuration and migration | 0.5d | Task 2 |
| 4 | Add ICredentialRepository and implementation | 0.5d | Task 3 |
| 5 | Add RegisterCredentialCommand and handler | 1d | Task 4 |
| 6 | Add credential registration endpoint | 0.5d | Task 5 |
| 7 | Add JWT token generation service | 1d | Task 1 |
| 8 | Add CredentialSignInCommand and handler | 1d | Task 4, Task 7 |
| 9 | Add credential sign-in endpoint | 0.5d | Task 8 |
| 10 | Add dual JWT Bearer authentication scheme | 1d | Task 7 |
| 11 | Update SessionValidationMiddleware excluded paths | 0.25d | Task 6, Task 9 |

---

### Task 1: Add JwtOption and configuration

- **Summary**: Create `JwtOption` class in `Expense.Shared/Options/` and register it in `Program.cs`. Add the `Jwt` section to `appsettings.json` with `SecretKey`, `Issuer`, `Audience`, and `ExpirationMinutes`.
- **Deliverable**: `JwtOption.cs` + updated `appsettings.json` + registration in `Program.cs`.
- **Dependencies**: None
- **Acceptance Criteria**:
  - Given a valid `Jwt` section in `appsettings.json`, When the app starts, Then `IOptions<JwtOption>` resolves with the configured values.
  - Given the `Jwt:SecretKey` is missing or empty, When the app starts, Then startup fails with a clear validation error.

---

### Task 2: Add UserCredential domain entity

- **Summary**: Create `UserCredential` entity in `Authorization/Domain/Models/` extending `AuditEntity<Guid>`. Fields: `UserId` (FK to `User`), `PasswordHash`. Include a `static Create(...)` factory method. Add navigation property on `User` entity.
- **Deliverable**: `UserCredential.cs` entity class + updated `User.cs` with navigation property.
- **Dependencies**: None
- **Acceptance Criteria**:
  - Given a valid `userId` and `passwordHash`, When `UserCredential.Create(userId, passwordHash)` is called, Then a new `UserCredential` is returned with a generated `Id` and the provided values.
  - Given the `UserCredential` entity, Then it has a `UserId` property linking to `User` and a `PasswordHash` string property with private setters.

---

### Task 3: Add EF configuration and migration

- **Summary**: Add EF model builder configuration for `UserCredential` in the Authorization module. Configure the `UserCredentials` table in the `authorization` schema with a unique index on `UserId`. Add `DbSet<UserCredential>` to `AuthorizationContext`. Generate migration.
- **Deliverable**: EF model builder class + `DbSet` + migration files.
- **Dependencies**: Task 2
- **Acceptance Criteria**:
  - Given the migration is applied, When querying the database, Then `[authorization].[UserCredentials]` table exists with columns `Id`, `UserId`, `PasswordHash`, `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`.
  - Given the `UserCredentials` table, Then `UserId` has a unique index and a foreign key to `[authorization].[Users]`.

---

### Task 4: Add ICredentialRepository and implementation

- **Summary**: Create `ICredentialRepository` interface in `Domain/Repositories/` with `FindByUserIdAsync(Guid userId)` and `CreateAsync(UserCredential credential)`. Implement in `Infrastructure/Repositories/CredentialRepository.cs`. Register in `InfrastructureRegistration`.
- **Deliverable**: `ICredentialRepository.cs` interface + `CredentialRepository.cs` implementation + DI registration.
- **Dependencies**: Task 3
- **Acceptance Criteria**:
  - Given a `UserCredential` exists for a user, When `FindByUserIdAsync(userId)` is called, Then the credential is returned.
  - Given no credential exists, When `FindByUserIdAsync(userId)` is called, Then `null` is returned.
  - Given a valid `UserCredential`, When `CreateAsync(credential)` is called, Then the credential is persisted to the database.

---

### Task 5: Add RegisterCredentialCommand and handler

- **Summary**: Create `RegisterCredentialCommand(string Email, string Password)` implementing `ICommand`. Create `RegisterCredentialCommandHandler` that: (1) finds the user by email, (2) checks no credential exists, (3) hashes password with BCrypt, (4) creates and persists `UserCredential`. Add FluentValidation validator for password (min length 8, must contain uppercase, lowercase, digit).
- **Deliverable**: Command record + handler + validator. NuGet: `BCrypt.Net-Next`.
- **Dependencies**: Task 4
- **Acceptance Criteria**:
  - Given an existing user with no credential, When `RegisterCredentialCommand` is handled, Then a `UserCredential` is created with a BCrypt-hashed password.
  - Given an existing user who already has a credential, When `RegisterCredentialCommand` is handled, Then `BusinessException` is thrown (409 Conflict).
  - Given a non-existent email, When `RegisterCredentialCommand` is handled, Then `NotFoundException` is thrown.
  - Given a password shorter than 8 characters, When the command is validated, Then a validation error is returned before the handler executes.

---

### Task 6: Add credential registration endpoint

- **Summary**: Create `CredentialEndpoints` Carter module with `POST /api/auth/credential/register`. Accepts `RegisterCredentialRequest { Email, Password }`, dispatches `RegisterCredentialCommand` via MediatR, returns `201 Created`.
- **Deliverable**: `CredentialEndpoints.cs` Carter module with the register route.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given a valid request body, When `POST /api/auth/credential/register` is called, Then `201 Created` is returned.
  - Given an invalid password, When the endpoint is called, Then `400 Bad Request` with validation errors is returned.
  - Given a duplicate credential, When the endpoint is called, Then `409 Conflict` is returned.

---

### Task 7: Add JWT token generation service

- **Summary**: Create `IJwtTokenService` interface and `JwtTokenService` implementation in the Authorization module. Method: `GenerateToken(User user)` returns a signed JWT string with claims: `iss` (from config), `sub` (user Id), `aud` (from config), `exp`, `iat`, `email`. Sign with HMAC-SHA256 using `JwtOption.SecretKey`. Register in DI.
- **Deliverable**: `IJwtTokenService.cs` + `JwtTokenService.cs` + DI registration.
- **Dependencies**: Task 1
- **Acceptance Criteria**:
  - Given a valid `User`, When `GenerateToken(user)` is called, Then a JWT string is returned containing `iss`, `sub`, `aud`, `exp`, `iat`, and `email` claims.
  - Given the returned JWT, When decoded, Then `sub` equals the user's `Id` as string and `email` equals the user's `Email`.
  - Given `JwtOption.ExpirationMinutes` is 60, When the token is generated, Then `exp` is 60 minutes after `iat`.

---

### Task 8: Add CredentialSignInCommand and handler

- **Summary**: Create `CredentialSignInCommand(string Email, string Password)` implementing `ICommand<AuthenticationDto>`. Create `CredentialSignInCommandHandler` that: (1) finds user + credential by email, (2) verifies password with BCrypt, (3) generates JWT via `IJwtTokenService`, (4) creates session in `IMemoryCache`, (5) caches scopes, (6) returns `AuthenticationDto`. On failure, return generic "invalid credentials" (no email enumeration).
- **Deliverable**: Command record + handler.
- **Dependencies**: Task 4, Task 7
- **Acceptance Criteria**:
  - Given valid email and password, When `CredentialSignInCommand` is handled, Then `AuthenticationDto` is returned with `AccessToken` (self-issued JWT), `SessionId`, and `ExpiresIn`.
  - Given valid credentials, When sign-in succeeds, Then `Session:{sessionId}` is stored in `IMemoryCache` with sliding expiration from `SessionOption.TimeoutMinutes`.
  - Given valid credentials, When sign-in succeeds, Then `Scopes:{email}` is cached with the user's resolved scopes.
  - Given wrong password, When `CredentialSignInCommand` is handled, Then `BusinessException("Invalid credentials")` is thrown (401).
  - Given non-existent email, When `CredentialSignInCommand` is handled, Then the same `BusinessException("Invalid credentials")` is thrown (no email enumeration).

---

### Task 9: Add credential sign-in endpoint

- **Summary**: Add `POST /api/auth/credential/signin` route to `CredentialEndpoints` Carter module. Accepts `CredentialSignInRequest { Email, Password }`, dispatches `CredentialSignInCommand`, returns `200 OK` with `AuthenticationDto`.
- **Deliverable**: Updated `CredentialEndpoints.cs` with sign-in route.
- **Dependencies**: Task 8
- **Acceptance Criteria**:
  - Given valid credentials, When `POST /api/auth/credential/signin` is called, Then `200 OK` with `AuthenticationDto` (matching SSO response shape) is returned.
  - Given invalid credentials, When the endpoint is called, Then `401 Unauthorized` is returned.

---

### Task 10: Add dual JWT Bearer authentication scheme

- **Summary**: Update `AuthenticationRegistration.cs` to support two JWT Bearer schemes: (1) the existing Auth0 scheme (default), (2) a new `"LocalJwt"` scheme validating self-issued tokens with the symmetric key from `JwtOption`. Use a `PolicyScheme` as the default that inspects the token's `iss` claim to route to the correct scheme. Token validation parameters: `ValidateIssuer: true`, `ValidateAudience: true`, `ValidateLifetime: true`, `ValidateIssuerSigningKey: true`.
- **Deliverable**: Updated `AuthenticationRegistration.cs` with dual-scheme configuration.
- **Dependencies**: Task 7
- **Acceptance Criteria**:
  - Given a self-issued JWT with the correct issuer, When the token is sent in `Authorization: Bearer`, Then it is validated by the local scheme and `HttpContext.User` is populated.
  - Given an Auth0-issued JWT, When the token is sent, Then it is validated by the existing Auth0 scheme (no regression).
  - Given an expired self-issued JWT, When the token is sent, Then `401 Unauthorized` is returned.
  - Given a JWT signed with a wrong key, When the token is sent, Then `401 Unauthorized` is returned.

---

### Task 11: Update SessionValidationMiddleware excluded paths

- **Summary**: Add `/api/auth/credential/signin` and `/api/auth/credential/register` to the excluded paths list in `SessionValidationMiddleware` so these endpoints bypass session validation.
- **Deliverable**: Updated `SessionValidationMiddleware.cs`.
- **Dependencies**: Task 6, Task 9
- **Acceptance Criteria**:
  - Given an unauthenticated request to `POST /api/auth/credential/signin`, When the request is processed, Then `SessionValidationMiddleware` does not check for `X-Session-Id`.
  - Given an unauthenticated request to `POST /api/auth/credential/register`, When the request is processed, Then `SessionValidationMiddleware` does not check for `X-Session-Id`.

---

## Dependency Graph

```text
Phase 1 (parallel):
  Task 1: JwtOption + config ─────────────────┐
  Task 2: UserCredential entity ──┐            │
                                  │            │
Phase 2:                          ▼            │
  Task 3: EF config + migration ──┐            │
                                  │            │
Phase 3 (parallel):               ▼            ▼
  Task 4: ICredentialRepository ──┐  Task 7: JWT token service
                                  │            │
Phase 4 (parallel):               ▼            │
  Task 5: Register handler ──┐    │            │
                              │   ▼            ▼
Phase 5 (parallel):           ▼   Task 8: SignIn handler
  Task 6: Register endpoint       Task 10: Dual JWT scheme
                              │            │
Phase 6:                      ▼            ▼
  Task 9: SignIn endpoint ─────────────────┐
                                           │
Phase 7:                                   ▼
  Task 11: Update middleware excluded paths
```

**Parallelizable groups:**

- **Group A** (no dependencies): Task 1, Task 2
- **Group B** (after Task 2): Task 3
- **Group C** (after Task 3 / Task 1): Task 4, Task 7
- **Group D** (after Task 4): Task 5; (after Task 4 + Task 7): Task 8; (after Task 7): Task 10
- **Group E** (after Task 5): Task 6; (after Task 8): Task 9
- **Group F** (after Task 6 + Task 9): Task 11

**Total estimated effort:** ~7 days (single developer), ~4 days with parallelization.
