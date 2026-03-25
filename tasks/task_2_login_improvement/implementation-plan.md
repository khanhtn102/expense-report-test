# Implementation Plan: Login Improvement — Self-Managed Credentials

## 1. Technical Task Overview

Add a self-managed credential authentication flow alongside the existing Auth0 SSO. The system will:

- Store BCrypt-hashed passwords in a `UserCredentials` table linked to existing `Users`.
- Self-issue RFC 7519 JWTs signed with HMAC-SHA256, containing standard claims (`iss`, `sub`, `aud`, `exp`, `iat`, `email`).
- Configure dual JWT Bearer authentication — a `PolicyScheme` routes tokens by `iss` claim to either the Auth0 scheme or the local scheme.
- Reuse the existing session management (`IMemoryCache` + `X-Session-Id`) and scope resolution (`GetUserScopesQuery`) so that downstream middleware and authorization work identically for both flows.
- Return the same `AuthenticationDto` response shape from the credential sign-in endpoint.

No state machine or RBAC changes. No modifications to the Auth0 flow.

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/Authorization/Authorization`
- **Target Layers**: `Domain/Models`, `Domain/Repositories`, `Command/Commands`, `Command/CommandHandlers`, `Infrastructure/ModelBuilders`, `Infrastructure/Repositories`, `Infrastructure/Services`, `APIs`
- **Shared Infrastructure Touched**:
  - `Expense.Shared/Options/` — new `JwtOption.cs`
  - `Expense.Api/AuthenticationRegistration.cs` — dual JWT scheme
  - `Expense.Api/Program.cs` — register `JwtOption`
  - `Expense.Api/appsettings.json` — new `Jwt` section
- **EF Migrations Required**: Yes — `AuthorizationContext`, new `UserCredentials` table
- **NuGet Packages**: `BCrypt.Net-Next` added to `Authorization.csproj`
- **DECISIONS.md Entries**:
  - ADR-005: Self-managed credentials use BCrypt (salt embedded in hash, no separate salt column) with HMAC-SHA256 JWT signing. Auth0 flow unchanged.

## 3. Step-by-Step Implementation Blueprint

---

### Step 1: Add `JwtOption` configuration class

- **Target File**: `expense-report/Expense.Shared/Options/JwtOption.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public class JwtOption
      SecretKey   : string    — HMAC-SHA256 signing key (min 32 chars)
      Issuer      : string    — JWT `iss` claim value
      Audience    : string    — JWT `aud` claim value
      ExpirationMinutes : int — token lifetime (default: 60)
  ```
  - Follow the same pattern as `SessionOption.cs` — plain POCO, no validation attributes.

---

### Step 2: Register `JwtOption` and add config section

- **Target File**: `expense-report/Expense.Api/Program.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `builder.Services.Configure<JwtOption>(builder.Configuration.GetSection("Jwt"));` alongside the existing `Configure<IdentityOption>` and `Configure<SessionOption>` calls.

- **Target File**: `expense-report/Expense.Api/appsettings.json`
- **Action**: Modify
- **Design Specifications**:
  - Add new `Jwt` section:
    ```json
    "Jwt": {
      "SecretKey": "<min-32-char-secret-for-hmac-sha256>",
      "Issuer": "expense-report-api",
      "Audience": "expense-report-client",
      "ExpirationMinutes": 60
    }
    ```

---

### Step 3: Add `UserCredential` domain entity

- **Target File**: `expense-report/Modules/Authorization/Authorization/Domain/Models/UserCredential.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  internal class UserCredential : AuditEntity<Guid>
      UserId       : Guid     — FK to User (private set)
      PasswordHash : string   — BCrypt hash (private set)
      User         : virtual User — navigation property (private set)

      static UserCredential Create(Guid userId, string passwordHash)
          — sets Id = Utils.GetNewGuid(), UserId, PasswordHash
          — private constructor
  ```
  - Extends `AuditEntity<Guid>` (not `Aggregate` — this is not an aggregate root, it's owned by the User context).
  - `internal` visibility per module conventions.

---

### Step 4: Add navigation property on `User`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Domain/Models/User.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add property: `public virtual UserCredential? Credential { get; private set; }` — one-to-one, nullable (SSO-only users have no credential).

---

### Step 5: Add EF model builder for `UserCredential`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/ModelBuilders/UserCredentialBuilder.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public static class UserCredentialBuilder
      static void BuildUserCredential(this ModelBuilder modelBuilder)
          — entity.ToTable("UserCredential")
          — entity.HasKey(e => e.Id)
          — entity.Property(e => e.PasswordHash).IsRequired()
          — entity.HasOne(e => e.User)
                  .WithOne(u => u.Credential)
                  .HasForeignKey<UserCredential>(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade)
          — entity.HasIndex(e => e.UserId).IsUnique()
  ```
  - Follow exact pattern of `UserBuilder.cs`.

---

### Step 6: Register `UserCredential` in `AuthorizationContext`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/AuthorizationContext.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `public DbSet<UserCredential> UserCredentials { get; set; }`
  - Add `modelBuilder.BuildUserCredential();` in `OnModelCreating` after `BuildUser()`.

---

### Step 7: Generate EF migration

- **Action**: Run CLI command
- **Command**:
  ```bash
  cd expense-report
  dotnet ef migrations add AddUserCredential \
    --project Modules/Authorization/Authorization \
    --startup-project Expense.Api \
    --context AuthorizationContext
  ```

---

### Step 8: Add `BCrypt.Net-Next` NuGet package

- **Target File**: `expense-report/Modules/Authorization/Authorization/Authorization.csproj`
- **Action**: Modify
- **Design Specifications**:
  - Add `<PackageReference Include="BCrypt.Net-Next" Version="4.0.3" />`

---

### Step 9: Add `IJwtTokenService` interface

- **Target File**: `expense-report/Modules/Authorization/Authorization/Domain/Repositories/IJwtTokenService.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public interface IJwtTokenService
      string GenerateToken(User user)
          — returns signed JWT string with iss, sub, aud, exp, iat, email claims
  ```
  - Lives in `Domain/Repositories/` alongside other service interfaces (follows `IAuthenticationRepository` pattern).
  - `public` visibility — interface is part of the module's contract.

---

### Step 10: Add `JwtTokenService` implementation

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/Services/JwtTokenService.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  internal class JwtTokenService : IJwtTokenService
      Constructor: IOptions<JwtOption> jwtOption

      string GenerateToken(User user)
          — Create symmetric key from JwtOption.SecretKey (new SymmetricSecurityKey)
          — Create SigningCredentials with HmacSha256
          — Build claims:
              "sub"   = user.Id.ToString()
              "email" = user.Email
              "iat"   = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
          — Create JwtSecurityToken with:
              issuer   = JwtOption.Issuer
              audience = JwtOption.Audience
              claims
              expires  = DateTime.UtcNow.AddMinutes(JwtOption.ExpirationMinutes)
              signingCredentials
          — Return new JwtSecurityTokenHandler().WriteToken(token)
  ```
  - Uses `System.IdentityModel.Tokens.Jwt` (already available via the `Microsoft.IdentityModel.Protocols.OpenIdConnect` package).

---

### Step 11: Add credential request DTOs

- **Target File**: `expense-report/Modules/Authorization/Authorization/Domain/Dtos/Requests/RegisterCredentialRequest.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public class RegisterCredentialRequest
      Email    : string
      Password : string
  ```

- **Target File**: `expense-report/Modules/Authorization/Authorization/Domain/Dtos/Requests/CredentialSignInRequest.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public class CredentialSignInRequest
      Email    : string
      Password : string
  ```

---

### Step 12: Add `RegisterCredentialCommand` and validator

- **Target File**: `expense-report/Modules/Authorization/Authorization/Command/Commands/RegisterCredentialCommand.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public record RegisterCredentialCommand(string Email, string Password) : ICommand;

  public class RegisterCredentialCommandValidator : AbstractValidator<RegisterCredentialCommand>
      — RuleFor Email: NotEmpty, MaximumLength(100), EmailAddress
      — RuleFor Password: NotEmpty, MinimumLength(8),
          Matches("[A-Z]") "must contain uppercase",
          Matches("[a-z]") "must contain lowercase",
          Matches("[0-9]") "must contain digit"
  ```

---

### Step 13: Add `RegisterCredentialCommandHandler`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Command/CommandHandlers/RegisterCredentialCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  internal class RegisterCredentialCommandHandler(
      ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
      : ICommandHandler<RegisterCredentialCommand>

      Handle(RegisterCredentialCommand request, CancellationToken ct)
          1. Query User by Email (include Credential navigation)
          2. If user is null → throw BusinessException("User not found")
             Note: using BusinessException, not NotFoundException, to avoid
             leaking whether the email exists to unauthenticated callers.
          3. If user.Credential is not null → throw BusinessException("Credential already exists")
          4. Hash password: BCrypt.Net.BCrypt.HashPassword(request.Password)
          5. Create entity: UserCredential.Create(user.Id, hashedPassword)
          6. aggregateArgument.Context.UserCredentials.Add(credential)
          7. await SaveChangesAsync(ct)
          8. Return Unit.Value
  ```

---

### Step 14: Add `CredentialSignInCommand`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Command/Commands/CredentialSignInCommand.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public record CredentialSignInCommand(string Email, string Password) : ICommand<AuthenticationDto>;
  ```

---

### Step 15: Add `CredentialSignInCommandHandler`

- **Target File**: `expense-report/Modules/Authorization/Authorization/Command/CommandHandlers/CredentialSignInCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  internal class CredentialSignInCommandHandler(
      ApplicationAggregateArgument<AuthorizationContext> aggregateArgument,
      IJwtTokenService jwtTokenService,
      IMemoryCache memoryCache,
      IOptions<SessionOption> sessionOption,
      IOptions<JwtOption> jwtOption,
      ISender sender)
      : ICommandHandler<CredentialSignInCommand, AuthenticationDto>

      Handle(CredentialSignInCommand request, CancellationToken ct)
          1. Query User by Email (include Credential navigation)
          2. If user is null OR user.Credential is null
             → throw BusinessException("Invalid credentials")
               (generic message — prevents email enumeration)
          3. Verify: BCrypt.Net.BCrypt.Verify(request.Password, user.Credential.PasswordHash)
             If false → throw BusinessException("Invalid credentials")
          4. Generate JWT: jwtTokenService.GenerateToken(user)
          5. Create sessionId = Guid.NewGuid().ToString()
          6. Cache session:
             var slidingExpiration = TimeSpan.FromMinutes(sessionOption.Value.TimeoutMinutes)
             var cacheOptions = new MemoryCacheEntryOptions { SlidingExpiration = slidingExpiration }
             memoryCache.Set($"{CacheKey.SessionPrefix}{sessionId}", sessionId, cacheOptions)
          7. Cache scopes:
             var scopes = await sender.Send(new GetUserScopesQuery(user.Email), ct)
             memoryCache.Set($"{CacheKey.ScopesPrefix}{user.Email}", scopes, cacheOptions)
          8. Return new AuthenticationDto
             {
                 AccessToken = jwt,
                 SessionId = sessionId,
                 ExpiresIn = jwtOption.Value.ExpirationMinutes * 60,
                 TokenType = "Bearer",
                 RefreshToken = null,   // no refresh token for credential flow
                 IdToken = null         // no id token for credential flow
             }
  ```
  - Mirrors `SingInCommandHandler` session/scope caching logic exactly.
  - `RefreshToken` and `IdToken` are null — these are Auth0-specific. The credential flow relies on session sliding expiration. A future task could add refresh token support.

---

### Step 16: Add `CredentialEndpoints` Carter module

- **Target File**: `expense-report/Modules/Authorization/Authorization/APIs/CredentialEndpoints.cs`
- **Action**: Create
- **Design Specifications**:
  ```
  public class CredentialEndpoints : CarterModule
      Constructor: base("/api/auth/credential")
          — WithTags("Credential Authentication")
          — IncludeInOpenApi()

      AddRoutes(IEndpointRouteBuilder app):

          POST "/register"
              — Accepts: RegisterCredentialRequest
              — Dispatches: RegisterCredentialCommand(request.Email, request.Password)
              — Returns: Results.Created() (201)
              — Produces: 201, 400 (validation), 400 (business rule)

          POST "/signin"
              — Accepts: CredentialSignInRequest
              — Dispatches: CredentialSignInCommand(request.Email, request.Password)
              — Returns: Results.Ok(result)
              — Produces: AuthenticationDto (200), 400 (invalid credentials)
  ```
  - Follows `AuthenticationEndpoints.cs` pattern.

---

### Step 17: Register `IJwtTokenService` in DI

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/InfrastructureRegistration.cs`
- **Action**: Modify
- **Design Specifications**:
  - In `AddRepositories()` method, add:
    ```
    services.AddScoped<IJwtTokenService, JwtTokenService>();
    ```

---

### Step 18: Add dual JWT Bearer authentication scheme

- **Target File**: `expense-report/Expense.Api/AuthenticationRegistration.cs`
- **Action**: Modify
- **Design Specifications**:
  ```
  AddCustomAuthentication(services, configuration)
      — Define scheme names:
          const string Auth0Scheme = "Auth0"
          const string LocalJwtScheme = "LocalJwt"
          const string PolicyScheme = JwtBearerDefaults.AuthenticationScheme

      — services.AddAuthentication(PolicyScheme)
          .AddPolicyScheme(PolicyScheme, "Auto", options =>
          {
              options.ForwardDefaultSelector = context =>
              {
                  // Read the Bearer token from Authorization header
                  // Decode without validation to read "iss" claim
                  // If iss == configuration["Jwt:Issuer"] → return LocalJwtScheme
                  // Else → return Auth0Scheme
              }
          })
          .AddJwtBearer(Auth0Scheme, GetAuth0JwtBearerOptions(configuration))
          .AddJwtBearer(LocalJwtScheme, GetLocalJwtBearerOptions(configuration))

      GetAuth0JwtBearerOptions(configuration)
          — Same as existing GetJwtBearerOptions (Auth0 OpenID Connect discovery)
          — ValidateAudience: false (unchanged)
          — ValidateIssuer: true
          — ValidateLifetime: true
          — ValidateIssuerSigningKey: true

      GetLocalJwtBearerOptions(configuration)
          — No ConfigurationManager (no OpenID discovery)
          — TokenValidationParameters:
              ValidIssuer = configuration["Jwt:Issuer"]
              ValidAudience = configuration["Jwt:Audience"]
              IssuerSigningKey = new SymmetricSecurityKey(
                  Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]))
              ValidateIssuer: true
              ValidateAudience: true
              ValidateLifetime: true
              ValidateIssuerSigningKey: true
  ```
  - The `PolicyScheme` is the default scheme. It inspects the token's `iss` to decide which real scheme validates it.
  - Token decoding in the selector uses `JwtSecurityTokenHandler.ReadJwtToken()` (no signature validation — that's done by the selected scheme).

---

### Step 19: Update `SessionValidationMiddleware` excluded paths

- **Target File**: `expense-report/Modules/Authorization/Authorization/APIs/Middleware/SessionValidationMiddleware.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add to `ExcludedPaths` array:
    ```
    "/api/auth/credential/signin",
    "/api/auth/credential/register"
    ```

---

## 4. Security & Edge Cases

### Security

| Concern | Mitigation |
|---------|------------|
| **Password storage** | BCrypt with default work factor 12. Salt is auto-generated and embedded in the hash string. No separate salt column. |
| **Email enumeration** | Both "user not found" and "wrong password" return the same generic `BusinessException("Invalid credentials")`. No timing difference — BCrypt.Verify runs even if user is not found (use a dummy hash). |
| **JWT signing key** | HMAC-SHA256 with key from config. Key must be >= 32 characters. Startup should fail if key is too short. |
| **Password in transit** | HTTPS enforced. Request body with password must never be logged. |
| **Token forgery** | PolicyScheme selector reads `iss` from an unvalidated token only to choose the scheme — the chosen scheme then fully validates signature, expiry, issuer, and audience. |

### Edge Cases

| Case | Handling |
|------|----------|
| SSO-only user calls `/credential/signin` | User exists but has no `Credential` → `BusinessException("Invalid credentials")` |
| User tries to register credentials twice | `user.Credential != null` → `BusinessException("Credential already exists")` |
| Both Auth0 and local JWT valid for same user | Independent sessions. No conflict — `SessionValidationMiddleware` validates by `SessionId`, not token source. |
| Token without `iss` claim reaches PolicyScheme | Selector falls back to Auth0 scheme (default). Auth0 scheme rejects invalid token. |
| `Jwt:SecretKey` not configured | `JwtTokenService` constructor should throw `ArgumentException` if key is null/empty or < 32 chars. App fails fast at first DI resolution. |

### RBAC

- `POST /api/auth/credential/register` — **no auth required** (public endpoint, like SSO sign-in). The user must already exist in the `Users` table (created by an admin via `POST /api/users`).
- `POST /api/auth/credential/signin` — **no auth required** (public endpoint).
- After sign-in, all subsequent requests use the same `Authorization: Bearer` + `X-Session-Id` flow. Scope-based authorization works identically.

### EF Core Considerations

- `UserCredential` is loaded via `.Include(u => u.Credential)` when querying `Users` by email in the sign-in handler.
- No concurrent update concerns — credential creation is a one-time operation per user.
- Cascade delete: if a `User` is deleted, the `UserCredential` is deleted too (`DeleteBehavior.Cascade`).

---

## 5. File Summary

| # | File | Action |
|---|------|--------|
| 1 | `Expense.Shared/Options/JwtOption.cs` | Create |
| 2 | `Expense.Api/Program.cs` | Modify |
| 3 | `Expense.Api/appsettings.json` | Modify |
| 4 | `Authorization/Domain/Models/UserCredential.cs` | Create |
| 5 | `Authorization/Domain/Models/User.cs` | Modify |
| 6 | `Authorization/Infrastructure/ModelBuilders/UserCredentialBuilder.cs` | Create |
| 7 | `Authorization/Infrastructure/AuthorizationContext.cs` | Modify |
| 8 | Migration (CLI) | Generate |
| 9 | `Authorization/Authorization.csproj` | Modify |
| 10 | `Authorization/Domain/Repositories/IJwtTokenService.cs` | Create |
| 11 | `Authorization/Infrastructure/Services/JwtTokenService.cs` | Create |
| 12 | `Authorization/Domain/Dtos/Requests/RegisterCredentialRequest.cs` | Create |
| 13 | `Authorization/Domain/Dtos/Requests/CredentialSignInRequest.cs` | Create |
| 14 | `Authorization/Command/Commands/RegisterCredentialCommand.cs` | Create |
| 15 | `Authorization/Command/CommandHandlers/RegisterCredentialCommandHandler.cs` | Create |
| 16 | `Authorization/Command/Commands/CredentialSignInCommand.cs` | Create |
| 17 | `Authorization/Command/CommandHandlers/CredentialSignInCommandHandler.cs` | Create |
| 18 | `Authorization/APIs/CredentialEndpoints.cs` | Create |
| 19 | `Authorization/Infrastructure/InfrastructureRegistration.cs` | Modify |
| 20 | `Expense.Api/AuthenticationRegistration.cs` | Modify |
| 21 | `Authorization/APIs/Middleware/SessionValidationMiddleware.cs` | Modify |

**Total**: 12 new files, 9 modified files, 1 migration command.

---

When ready to generate code, tell me: **"Execute Step 1"**.
