# SSO — Authorization Code Flow

## 1. What Is the Authorization Code Flow?

The **Authorization Code Flow** (defined in [OAuth 2.0 RFC 6749 §4.1](https://datatracker.ietf.org/doc/html/rfc6749#section-4.1)) is the most secure OAuth grant type for server-side applications. It separates the user login experience from the API by routing through an **Identity Provider (Auth0)** — the application never sees the user's password.

The flow produces three tokens:

| Token | Lifespan | Purpose |
|---|---|---|
| `access_token` | Short (e.g. 1h) | Bearer token sent on every API request |
| `id_token` | Short (e.g. 1h) | JWT containing user identity claims (email, name) |
| `refresh_token` | Long (e.g. 30d) | Silently obtains a new `access_token` when it expires |

---

## 2. Why This Flow Was Chosen

The Authorization Code Flow was chosen over alternatives for the following reasons:

- **Authorization Code** (this flow) — the `code` is short-lived, single-use, and exchanged server-side. The tokens never travel through the browser URL bar. Suitable for server-side APIs.
- **Implicit Flow** — tokens returned directly in the URL fragment, visible in browser history and logs. Deprecated by OAuth 2.0 Security BCP.
- **Client Credentials** — machine-to-machine only, no user identity.
- **Resource Owner Password** — application handles the user's password directly. Violates the principle of not exposing credentials to the application.

---

## 3. High-Level Flow Diagram

```
┌──────────────┐          ┌─────────────────┐          ┌──────────────┐
│   Frontend   │          │   Expense API   │          │    Auth0     │
│  (Browser /  │          │  (This system)  │          │  (Identity   │
│   Mobile)    │          │                 │          │   Provider)  │
└──────┬───────┘          └────────┬────────┘          └──────┬───────┘
       │                           │                          │
       │  1. User clicks "Login"   │                          │
       │──────────────────────────────────────────────────►   │
       │                           │        Auth0 Login Page  │
       │◄──────────────────────────────────────────────────   │
       │  2. User enters credentials (handled entirely by Auth0)
       │──────────────────────────────────────────────────►   │
       │                           │                          │
       │  3. Auth0 redirects to RedirectUri with ?code=ABC    │
       │◄──────────────────────────────────────────────────   │
       │                           │                          │
       │  4. POST /api/auth/signin │                          │
       │     { "code": "ABC" }     │                          │
       │──────────────────────────►│                          │
       │                           │  5. POST /oauth/token    │
       │                           │     grant_type: authorization_code
       │                           │     code: ABC            │
       │                           │     client_id / secret   │
       │                           │     redirect_uri         │
       │                           │─────────────────────────►│
       │                           │                          │
       │                           │◄─────────────────────────│
       │                           │  6. { access_token,      │
       │                           │       id_token,          │
       │                           │       refresh_token }    │
       │                           │                          │
       │                           │  7. Store SessionId      │
       │                           │     in IMemoryCache      │
       │                           │     Pre-populate scopes  │
       │                           │                          │
       │◄──────────────────────────│                          │
       │  8. { access_token,       │                          │
       │       refresh_token,      │                          │
       │       session_id }        │                          │
       │                           │                          │
       │  9. Subsequent requests   │                          │
       │     Authorization: Bearer <access_token>             │
       │     X-Session-Id: <session_id>                       │
       │──────────────────────────►│                          │
       │                           │  10. Validate JWT        │
       │                           │      against Auth0       │
       │                           │      signing keys        │
       │                           │                          │
       │                           │  11. Validate SessionId  │
       │                           │      in IMemoryCache     │
       │                           │                          │
       │                           │  12. Resolve scopes      │
       │                           │      from DB / cache     │
       │◄──────────────────────────│                          │
       │  13. 200 OK + response    │                          │
```

---

## 4. Step-by-Step Implementation

### Step 1 — Frontend Redirects to Auth0

The frontend first calls `GET /api/auth/identity-configuration` to discover the Auth0 `authorize` URL, then redirects the user:

```
GET https://<tenant>.auth0.com/authorize
  ?response_type=code
  &client_id=<client_id>
  &redirect_uri=http://localhost:4200/auth/callback
  &scope=openid profile email
  &state=<random_nonce>
```

Auth0 renders its hosted login page. The application never touches the username or password.

### Step 2 — Auth0 Returns an Authorization Code

After successful authentication, Auth0 redirects to the `redirect_uri` with a short-lived, single-use **authorization code**:

```
http://localhost:4200/auth/callback?code=ABC123&state=<nonce>
```

The code is opaque to the frontend — it cannot be decoded or used directly. It is valid for ~60 seconds.

### Step 3 — Frontend Sends the Code to the API

The frontend extracts the code from the query string and sends it to the API:

```http
POST /api/auth/signin
Content-Type: application/json

{ "code": "ABC123" }
```

**Endpoint** — `AuthenticationEndpoints.cs`:

```csharp
app.MapPost("/signin", async (SignInRequest request, ISender sender) =>
{
    var command = new SignInCommand(request.Code);
    var result = await sender.Send(command);
    return result;
});
```

This endpoint is excluded from session validation and JWT authentication — it is public.

### Step 4 — API Exchanges the Code for Tokens

`SingInCommandHandler` delegates to `IAuthenticationRepository.ExchangeTokenAsync(code)`.

`AuthenticationRepository.ExchangeTokenAsync` posts to Auth0's token endpoint (discovered via OpenID Connect metadata):

```http
POST https://<tenant>.auth0.com/oauth/token
Content-Type: application/json

{
  "grant_type": "authorization_code",
  "client_id":  "<client_id>",
  "client_secret": "<client_secret>",
  "code": "ABC123",
  "redirect_uri": "http://localhost:4200/auth/callback"
}
```

Auth0 validates:
- The code is genuine and hasn't been used before
- The `client_secret` matches the registered application
- The `redirect_uri` matches exactly

Auth0 responds with three tokens (access, id, refresh).

> The `client_secret` is only known to the API server, never exposed to the browser. This is why the code exchange happens server-side.

### Step 5 — Session is Created and Scopes Pre-Populated

`SingInCommandHandler` does two things after receiving the tokens:

**1. Create a server-side session:**

```csharp
var sessionId = Guid.NewGuid().ToString();
var slidingExpiration = TimeSpan.FromMinutes(_sessionOption.Value.TimeoutMinutes); // default: 30 min

_memoryCache.Set(
    $"{CacheKey.SessionPrefix}{sessionId}",
    sessionId,
    new MemoryCacheEntryOptions { SlidingExpiration = slidingExpiration });
```

The session exists as a key in `IMemoryCache`. Its presence means the session is active. Each successful request extends the sliding expiration automatically.

**2. Pre-populate the scope cache:**

The `id_token` (a JWT) is decoded in-process (no network call) to extract the user's `email` claim. The user's DB scopes are then loaded and cached under `Scopes:{email}`:

```csharp
var email = ExtractEmail(tokenData.IdToken); // reads JWT claim locally
var scopes = await _sender.Send(new GetUserScopesQuery(email));
_memoryCache.Set($"{CacheKey.ScopesPrefix}{email}", scopes, cacheOptions);
```

This ensures the first authenticated request after sign-in has zero DB round-trips for scope resolution.

### Step 6 — API Returns Tokens to the Frontend

```json
{
  "accessToken":  "<jwt>",
  "idToken":      "<jwt>",
  "refreshToken": "<opaque>",
  "sessionId":    "11111111-2222-3333-4444-555555555555"
}
```

The frontend stores:
- `accessToken` — sent as `Authorization: Bearer <token>` on every request
- `refreshToken` — kept securely (HttpOnly cookie or secure storage) for silent renewal
- `sessionId` — sent as `X-Session-Id: <id>` on every request

---

## 5. Authenticated Request Validation

Every subsequent request passes through two guards in sequence:

### Guard 1 — JWT Validation (`JwtBearerMiddleware`)

`AuthenticationRegistration.cs` configures `JwtBearerDefaults.AuthenticationScheme`:

```csharp
options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
    metaDataUri,
    new OpenIdConnectConfigurationRetriever());

options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,          // must be the Auth0 tenant
    ValidateIssuerSigningKey = true, // must be signed by Auth0's RS256 key
    ValidateLifetime = true,         // must not be expired
    ValidateAudience = false,
};
```

The signing keys are fetched lazily from Auth0's JWKS endpoint (cached automatically by `ConfigurationManager`). No shared secret — Auth0 uses asymmetric RS256 signing.

### Guard 2 — Session Validation (`SessionValidationMiddleware`)

Runs **after** JWT validation, **before** authorization:

```
app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();   // ← here
app.UseAuthorization();
```

Logic:

```
1. Is the path excluded? (/api/auth/signin, /swagger, ...) → skip
2. Is the user NOT authenticated? → skip (JWT failed → already 401)
3. Is X-Session-Id header missing? → 401
4. Is sessionId NOT in IMemoryCache? → 401  (session expired or never existed)
5. Pass — sliding expiration is automatically extended by TryGetValue
```

This double-layer design means:
- A valid JWT alone is not enough to access protected resources
- A revoked session (logout) is immediately effective — the cache key is removed, and subsequent requests with a still-valid JWT are rejected

---

## 6. Token Refresh Flow

When the `access_token` expires, the frontend silently obtains a new one without requiring the user to log in again:

```http
POST /api/auth/refresh-token
Content-Type: application/json

{
  "refreshToken": "<opaque_token>",
  "sessionId":    "<current_session_id>"
}
```

`RefreshTokenCommandHandler` calls `IAuthenticationRepository.RefreshTokenAsync(refreshToken)` which posts to Auth0:

```http
POST https://<tenant>.auth0.com/oauth/token

{
  "grant_type":    "refresh_token",
  "client_id":     "<client_id>",
  "client_secret": "<client_secret>",
  "refresh_token": "<opaque_token>"
}
```

Auth0 issues a new `access_token` (and optionally rotates the `refresh_token`). The existing `sessionId` remains valid — the session is not recreated.

This endpoint is excluded from session validation so it can be called even when the access token has expired.

---

## 7. Logout

```http
POST /api/auth/logout
Authorization: Bearer <token>
X-Session-Id: <session_id>
Content-Type: application/json

{ "sessionId": "<session_id>" }
```

`LogoutCommandHandler` removes the session key from `IMemoryCache`:

```csharp
_memoryCache.Remove($"{CacheKey.SessionPrefix}{sessionId}");
```

The `access_token` is not invalidated at Auth0 (stateless JWTs cannot be revoked server-side without a blocklist). However, since `SessionValidationMiddleware` rejects requests without a valid session key, the user is effectively logged out immediately — even if the JWT hasn't expired yet.

---

## 8. Security Properties

| Property | How it is achieved |
|---|---|
| Password never reaches the API | Auth0 hosts the login page; the API only receives the authorization `code` |
| Code is single-use and short-lived | Auth0 invalidates the code after one use or after ~60 seconds |
| `client_secret` never exposed to browser | Token exchange happens server-side (API → Auth0) |
| Token signatures verified cryptographically | JwtBearerMiddleware validates RS256 signatures against Auth0 JWKS |
| Sessions can be revoked instantly | Removing the `IMemoryCache` key immediately blocks all requests for that session |
| Session expiry is sliding, not fixed | Every valid request extends the 30-minute window; idle sessions expire naturally |
| Scope changes take effect within 30 minutes | Scopes are cached with the same sliding expiration as the session |

---

## 9. Excluded Paths (No Auth Required)

The following paths bypass both JWT validation and session validation:

| Path | Reason |
|---|---|
| `POST /api/auth/signin` | Initiates authentication — no token exists yet |
| `GET /api/auth/identity-configuration` | Returns Auth0 `authorize` URL for the frontend |
| `POST /api/auth/refresh-token` | Called when `access_token` is already expired |
| `/swagger` | Developer tooling |
| `/health` | Infrastructure health probes |
