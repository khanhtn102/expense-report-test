# Analysis: Login Improvement — Self-Managed Credentials

## 1. Feature Overview

Add a second authentication method that lets users sign in with a username (email) and password managed by our system. This runs alongside the existing Auth0 SSO flow — it does not replace it.

**Why**: Some deployments or users may not have Auth0 access. A self-managed credential flow removes the external IdP dependency for basic authentication while keeping the same session and authorization model.

## 2. Scope Boundaries

### INCLUDED

- New `POST /api/auth/credential/register` endpoint — creates a password credential for an existing user.
- New `POST /api/auth/credential/signin` endpoint — authenticates with email + password, returns the same `AuthenticationDto` structure (JWT tokens + `SessionId`).
- Password hashing with a per-user salt (BCrypt or Argon2).
- `UserCredential` entity in the `authorization` schema storing hashed password + salt.
- Self-issued JWT tokens with standard RFC 7519 claims (`iss`, `sub`, `aud`, `exp`, `iat`, `email`).
- New JWT validation configuration for self-issued tokens (symmetric or asymmetric signing key from config).
- Session creation follows the same flow as SSO — `IMemoryCache` with sliding expiration, `X-Session-Id` header.
- Scope/RBAC resolution reuses the existing `GetUserScopesQuery` pipeline.
- New config section `Jwt` in `appsettings.json` for signing key, issuer, audience, and token lifetime.

### EXCLUDED

- Password reset / forgot password flow.
- Account lockout / brute-force protection (future enhancement).
- Email verification on registration.
- Migrating existing Auth0 users to self-managed credentials.
- Removing or modifying the existing Auth0 SSO flow.
- MFA / 2FA for credential-based login.
- Username as a separate field — email is the username (matches existing `User.Email`).

## 3. High-Level Flow Diagram

### Registration Flow

```mermaid
sequenceDiagram
    participant Client
    participant API as POST /api/auth/credential/register
    participant Handler as RegisterCredentialCommandHandler
    participant DB as AuthorizationContext

    Client->>API: { email, password }
    API->>Handler: RegisterCredentialCommand
    Handler->>DB: Find User by email
    alt User not found
        Handler-->>API: 404 Not Found
    end
    Handler->>DB: Check UserCredential exists
    alt Credential already exists
        Handler-->>API: 409 Conflict
    end
    Handler->>Handler: Hash password with BCrypt (auto-generates salt)
    Handler->>DB: Insert UserCredential (userId, hashedPassword)
    Handler-->>API: 201 Created
    API-->>Client: 201 Created
```

### Sign-In Flow

```mermaid
sequenceDiagram
    participant Client
    participant API as POST /api/auth/credential/signin
    participant Handler as CredentialSignInCommandHandler
    participant DB as AuthorizationContext
    participant Cache as IMemoryCache

    Client->>API: { email, password }
    API->>Handler: CredentialSignInCommand
    Handler->>DB: Find User + UserCredential by email
    alt User or credential not found
        Handler-->>API: 401 Unauthorized
    end
    Handler->>Handler: Verify password against stored hash
    alt Password mismatch
        Handler-->>API: 401 Unauthorized
    end
    Handler->>Handler: Generate JWT (iss, sub, aud, exp, iat, email)
    Handler->>Handler: Generate sessionId
    Handler->>Cache: Store Session:{sessionId} (sliding expiration)
    Handler->>DB: Query user scopes
    Handler->>Cache: Store Scopes:{email}
    Handler-->>API: AuthenticationDto (accessToken, sessionId)
    API-->>Client: 200 OK + AuthenticationDto
```

### JWT Validation (dual provider)

```mermaid
flowchart TD
    A[Incoming Request with Bearer Token] --> B{Token issuer?}
    B -->|Auth0 issuer| C[Validate with Auth0 OpenID keys]
    B -->|Self-issued issuer| D[Validate with local signing key]
    C --> E[Populate HttpContext.User]
    D --> E
    E --> F[SessionValidationMiddleware]
    F --> G[ScopeAuthorizationHandler]
```

## 4. Key Technical Changes

### Authorization Module

| Layer | Change |
|-------|--------|
| **Domain/Models** | New `UserCredential` entity — `UserId (FK)`, `PasswordHash`, linked to `User` |
| **Domain/Repositories** | New `ICredentialRepository` — `FindByEmailAsync`, `CreateAsync` |
| **Infrastructure** | New `CredentialRepository` implementation |
| **Infrastructure** | `AuthorizationContext` — add `DbSet<UserCredential>`, EF model builder config |
| **Command/Commands** | New `RegisterCredentialCommand(Email, Password)` |
| **Command/Commands** | New `CredentialSignInCommand(Email, Password)` |
| **Command/CommandHandlers** | New `RegisterCredentialCommandHandler` — validates user exists, hashes password, stores credential |
| **Command/CommandHandlers** | New `CredentialSignInCommandHandler` — verifies password, generates JWT, creates session |
| **APIs** | New `CredentialEndpoints` Carter module — `POST /api/auth/credential/register`, `POST /api/auth/credential/signin` |
| **Migrations** | New migration adding `UserCredentials` table to `authorization` schema |

### Expense.Api (Host)

| Layer | Change |
|-------|--------|
| **AuthenticationRegistration** | Add second JWT Bearer scheme for self-issued tokens (dual authentication) |
| **SessionValidationMiddleware** | Add `/api/auth/credential/signin` and `/api/auth/credential/register` to excluded paths |
| **appsettings.json** | New `Jwt` section: `SecretKey`, `Issuer`, `Audience`, `ExpirationMinutes` |

### Expense.Shared

| Layer | Change |
|-------|--------|
| **Options** | New `JwtOption` class — `SecretKey`, `Issuer`, `Audience`, `ExpirationMinutes` |

### Database Schema

```sql
-- authorization schema
CREATE TABLE [authorization].[UserCredentials] (
    Id              UNIQUEIDENTIFIER PRIMARY KEY,
    UserId          UNIQUEIDENTIFIER NOT NULL,
    PasswordHash    NVARCHAR(MAX)    NOT NULL,
    CreatedAt       DATETIME2        NOT NULL,
    CreatedBy       NVARCHAR(256)    NULL,
    UpdatedAt       DATETIME2        NULL,
    UpdatedBy       NVARCHAR(256)    NULL,
    IsDeleted       BIT              NOT NULL DEFAULT 0,
    CONSTRAINT FK_UserCredentials_Users FOREIGN KEY (UserId) REFERENCES [authorization].[Users](Id)
);
CREATE UNIQUE INDEX IX_UserCredentials_UserId ON [authorization].[UserCredentials](UserId);
```

## 5. Design & Risk Considerations

### Security

- **Password hashing**: Use BCrypt (`BCrypt.Net-Next` NuGet). BCrypt auto-generates a salt per hash — no separate salt column needed. Work factor of 12 (default).
- **JWT signing key**: Use HMAC-SHA256 with a secret key from config. Key must be at least 256 bits. For production, consider RSA asymmetric signing.
- **Timing attacks**: BCrypt's `Verify` is constant-time. Do not short-circuit on "user not found" — always run a dummy hash verification to prevent email enumeration.
- **Password in transit**: HTTPS required. Never log request bodies containing passwords.

### Backward Compatibility

- Existing Auth0 flow is unchanged. Dual JWT Bearer schemes validate tokens from both issuers.
- `SessionValidationMiddleware` and `ScopeAuthorizationHandler` work identically for both flows — they only care about the session cache and email claim, not the token source.
- `AuthenticationDto` response structure is reused — clients see the same shape.

### Edge Cases

| Edge Case | Mitigation |
|-----------|------------|
| User exists in `Users` table but has no credential (SSO-only user) | `POST /credential/signin` returns `401`. User must register credentials first via `/credential/register`. |
| User already has a credential and tries to register again | `POST /credential/register` returns `409 Conflict`. |
| Auth0 token and self-issued token both valid for same user | Both create independent sessions. `SessionValidationMiddleware` validates by `SessionId`, not by token source. No conflict. |
| JWT `SecretKey` not configured in appsettings | Fail fast at startup with a clear configuration validation error. |

### Performance

- BCrypt hashing takes ~250ms per operation (work factor 12). This is intentional for security but means sign-in is slower than SSO token exchange.
- No additional DB queries beyond what SSO already does (user lookup + scope resolution).

## 6. Implementation Strategy

### Phase 1: Infrastructure & Domain (DB + config)

- Add `JwtOption` to `Expense.Shared`.
- Add `UserCredential` entity to Authorization domain.
- Add EF configuration and migration.
- Register `JwtOption` in `Program.cs`.

### Phase 2: Credential Registration

- Add `RegisterCredentialCommand` + handler.
- Add `ICredentialRepository` + implementation.
- Add `POST /api/auth/credential/register` endpoint.
- Add FluentValidation validator for password rules.

### Phase 3: Credential Sign-In + JWT Issuance

- Add JWT token generation service.
- Add `CredentialSignInCommand` + handler.
- Add `POST /api/auth/credential/signin` endpoint.
- Add dual JWT Bearer scheme in `AuthenticationRegistration`.
- Update `SessionValidationMiddleware` excluded paths.

### Phase 4: Validation & Cleanup

- Verify both SSO and credential flows work end-to-end.
- Verify session and scope resolution work identically for both flows.
- Verify `AuthenticationDto` response matches the SSO structure.
