# Implementation Plan — Task 14: Register Scope Policies and Apply to All Endpoints

## 1. Technical Task Overview

Build the scope-based authorization infrastructure: a `ScopeRequirement` / `ScopeAuthorizationHandler` pair that resolves a user's granted scopes from `IMemoryCache` (populated on first access by `GetUserScopesQuery`), then register one named ASP.NET Core policy per scope constant, and finally replace all `.RequireAuthorization(p => p.RequireRole(...))` calls in the three Carter endpoint classes with `.RequireAuthorization(<ScopeConstant>)`.

---

## 2. Architectural & Scope Impact

- **Target Module(s)**:
  - `Expense.Shared` — `ScopeRequirement`, `ScopeAuthorizationHandler`
  - `Expense.Api` — policy registration extension, updated `Program.cs`
  - `Modules/ExpenseReport/ExpenseReport` — updated Carter endpoint classes
- **Target Layers**: `Expense.Shared` infrastructure, `Expense.Api` host, `APIs/`
- **Shared Infrastructure Touched**: `Expense.Shared.Consts.Caching` (`CacheKey.ScopesPrefix`), `MediatR.ISender` (to dispatch `GetUserScopesQuery`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: Document the scope resolution strategy — server-side DB/cache lookup (not JWT `scope` claim) — so that future developers understand why no Auth0 Action is required for scope injection into the token.

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create ScopeRequirement

- **Target File**: `expense-report/Expense.Shared/Authorization/ScopeRequirement.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `Expense.Shared.Authorization` (file-scoped)
  - `public sealed class ScopeRequirement : IAuthorizationRequirement`
  - Constructor: `public ScopeRequirement(string scope)`
  - Property: `public string Scope { get; }` — the required scope string (e.g. `"expense-reports:create"`)

---

### Step 2: Create ScopeAuthorizationHandler

- **Target File**: `expense-report/Expense.Shared/Authorization/ScopeAuthorizationHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `Expense.Shared.Authorization` (file-scoped)
  - `public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>`
  - Constructor dependencies: `IMemoryCache cache`, `ISender sender`
  - Override: `protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)`
  - Resolution logic (intent only — no code bodies):
    1. Extract `email` from `context.User` via `ClaimTypes.Email` → if null/empty, return (fail)
    2. Build cache key: `CacheKey.ScopesPrefix + email`
    3. If cache miss: `await sender.Send(new GetUserScopesQuery(email))` → store result in cache with `SlidingExpiration = TimeSpan.FromMinutes(30)`
    4. If cached scopes list contains `requirement.Scope` → `context.Succeed(requirement)`; otherwise, return (fail implicitly)
  - **Note**: `GetUserScopesQuery` lives in the `Authorization` module (namespace `Authorization.Query.Queries`). Since `ScopeAuthorizationHandler` is in `Expense.Shared` which cannot reference `Authorization`, the handler must use MediatR dispatch (`ISender.Send`) by record type — which requires `Authorization` to be referenced. **Resolution**: move `GetUserScopesQuery` to `Expense.Shared.Contracts` OR keep the handler in `Expense.Api` (which does reference `Authorization`). **Recommended**: place `ScopeAuthorizationHandler` in `Expense.Api` rather than `Expense.Shared` to avoid a circular dependency.

---

### Step 3: Create ScopeAuthorizationHandler in Expense.Api

- **Target File**: `expense-report/Expense.Api/Authorization/ScopeAuthorizationHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `Expense.Api.Authorization` (file-scoped)
  - `internal sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>`
  - Constructor: `IMemoryCache cache`, `ISender sender`
  - Implements the resolution logic from Step 2 — now `GetUserScopesQuery` is accessible since `Expense.Api` references `Authorization`
  - `ScopeRequirement` is still in `Expense.Shared.Authorization` (Step 1) — `Expense.Api` references `Expense.Shared` transitively

---

### Step 4: Create scope policy registration extension

- **Target File**: `expense-report/Expense.Api/Authorization/ScopePolicyRegistration.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `Expense.Api.Authorization` (file-scoped)
  - `public static class ScopePolicyRegistration`
  - Method: `public static IServiceCollection AddExpenseReportScopePolicies(this IServiceCollection services)`
  - Registers `ScopeAuthorizationHandler` as `IAuthorizationHandler` (scoped)
  - Calls `services.AddAuthorization(options => { ... })` adding one named policy per scope:

  | Policy name (string) | Requirement |
  | --- | --- |
  | `ExpenseReportScopes.Create` | `new ScopeRequirement(ExpenseReportScopes.Create)` |
  | `ExpenseReportScopes.Read` | `new ScopeRequirement(ExpenseReportScopes.Read)` |
  | `ExpenseReportScopes.Update` | `new ScopeRequirement(ExpenseReportScopes.Update)` |
  | `ExpenseReportScopes.Delete` | `new ScopeRequirement(ExpenseReportScopes.Delete)` |
  | `ExpenseReportScopes.Submit` | `new ScopeRequirement(ExpenseReportScopes.Submit)` |
  | `ExpenseReportScopes.Reset` | `new ScopeRequirement(ExpenseReportScopes.Reset)` |
  | `ExpenseReportScopes.ReadAll` | `new ScopeRequirement(ExpenseReportScopes.ReadAll)` |
  | `ExpenseReportScopes.Approve` | `new ScopeRequirement(ExpenseReportScopes.Approve)` |
  | `ExpenseReportScopes.Reject` | `new ScopeRequirement(ExpenseReportScopes.Reject)` |
  | `ExpenseItemScopes.Create` | `new ScopeRequirement(ExpenseItemScopes.Create)` |
  | `ExpenseItemScopes.Update` | `new ScopeRequirement(ExpenseItemScopes.Update)` |
  | `ExpenseItemScopes.Delete` | `new ScopeRequirement(ExpenseItemScopes.Delete)` |

---

### Step 5: Register policies in Program.cs

- **Target File**: `expense-report/Expense.Api/Program.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `using Expense.Api.Authorization;`
  - After `builder.Services.AddCustomAuthentication(...)`, add: `builder.Services.AddExpenseReportScopePolicies()`

---

### Step 6: Update ExpenseReportEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/ExpenseReportEndpoints.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `using ExpenseReport.Domain;` (for scope constants)
  - Replace each `.RequireAuthorization(p => p.RequireRole("user"))` with the matching scope policy:

  | Route | Replace with |
  | --- | --- |
  | GET `/` | `.RequireAuthorization(ExpenseReportScopes.Read)` |
  | GET `/{id}` | `.RequireAuthorization(ExpenseReportScopes.Read)` |
  | POST `/` | `.RequireAuthorization(ExpenseReportScopes.Create)` |
  | PUT `/{id}` | `.RequireAuthorization(ExpenseReportScopes.Update)` |
  | DELETE `/{id}` | `.RequireAuthorization(ExpenseReportScopes.Delete)` |
  | POST `/{id}/submit` | `.RequireAuthorization(ExpenseReportScopes.Submit)` |
  | POST `/{id}/reset` | `.RequireAuthorization(ExpenseReportScopes.Reset)` |

---

### Step 7: Update ExpenseItemEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/ExpenseItemEndpoints.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `using ExpenseReport.Domain;`
  - Replace each `.RequireAuthorization(p => p.RequireRole("user"))`:

  | Route | Replace with |
  | --- | --- |
  | POST `/` | `.RequireAuthorization(ExpenseItemScopes.Create)` |
  | PUT `/{itemId}` | `.RequireAuthorization(ExpenseItemScopes.Update)` |
  | DELETE `/{itemId}` | `.RequireAuthorization(ExpenseItemScopes.Delete)` |

---

### Step 8: Update AdminExpenseReportEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/AdminExpenseReportEndpoints.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add `using ExpenseReport.Domain;`
  - Replace each `.RequireAuthorization(p => p.RequireRole("admin"))`:

  | Route | Replace with |
  | --- | --- |
  | GET `/` | `.RequireAuthorization(ExpenseReportScopes.ReadAll)` |
  | GET `/{id}` | `.RequireAuthorization(ExpenseReportScopes.ReadAll)` |
  | POST `/{id}/approve` | `.RequireAuthorization(ExpenseReportScopes.Approve)` |
  | POST `/{id}/reject` | `.RequireAuthorization(ExpenseReportScopes.Reject)` |

---

## 4. Security & Edge Cases

- **Scope resolution via DB/cache**: scopes are loaded once per user per cache-expiry window (30 min sliding) — no DB call on every request. Cache key: `"Scopes:{email}"`. The `IMemoryCache` instance is the same one used by the session middleware.
- **Missing email claim**: if the JWT has no `email` claim (e.g. machine-to-machine token), `ScopeAuthorizationHandler` fails immediately → 403. All user-facing tokens from Auth0 include `email`.
- **Policy name = scope string**: `services.AddAuthorization(options => options.AddPolicy(ExpenseReportScopes.Create, ...))` — the policy name is the exact scope string. `.RequireAuthorization(ExpenseReportScopes.Create)` passes that string as the policy name. These must be identical.
- **`AddAuthorization` called twice**: `AddExpenseReportScopePolicies()` calls `services.AddAuthorization(...)`. `Program.cs` may also call it (e.g. for default policy). ASP.NET Core merges multiple `AddAuthorization` calls — this is safe.
- **Handler placement in `Expense.Api`**: `ScopeAuthorizationHandler` is intentionally in `Expense.Api` (not `Expense.Shared`) to avoid a dependency cycle where `Expense.Shared` would need to reference `Authorization` module for `GetUserScopesQuery`. Document this in the Authorization folder's README or a comment.
- **Cache invalidation**: if a user's roles change at runtime, the cached scopes remain stale until the 30-minute sliding window expires. This is acceptable for the current requirements — no real-time role revocation is in scope.
