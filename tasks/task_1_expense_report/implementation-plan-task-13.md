# Implementation Plan — Task 13: Data Seeder for Roles, Functions, and Scopes

## 1. Technical Task Overview

Implement `AuthorizationDataSeeder : IDataSeeder` inside the `Authorization` module. On startup it idempotently inserts 2 `Role` rows, 12 `Function` rows (one per scope string), and 12 `RoleFunction` join rows into the `authorization` schema. The seeder is registered as `IDataSeeder` in DI and invoked from `UseAuthorizationModule()` after `UseMigration<AuthorizationContext>()`. All scope strings are hardcoded literals — the seeder must not reference the `ExpenseReport` module.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/Authorization/Authorization`
- **Target Layers**: `Infrastructure/` (seeder), `AuthorizationModule.cs` (wire-up)
- **Shared Infrastructure Touched**: `Expense.Shared.Data.Seed` (`IDataSeeder`), `Expense.Shared.Data` (`Migration` helper)
- **EF Migrations Required**: No (tables already created by the existing `Init` migration)
- **DECISIONS.md Entries**: None (scope strings are defined in Task 12 plan)

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Add ScopesPrefix cache key

- **Target File**: `expense-report/Expense.Shared/Consts/Caching/CacheKey.cs`
- **Action**: Modify
- **Design Specifications**:
  - Add: `public const string ScopesPrefix = "Scopes:";`
  - Used by `ScopeAuthorizationHandler` (Task 14) to cache per-user scope lists.

---

### Step 2: Create AuthorizationDataSeeder

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/AuthorizationDataSeeder.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `Authorization.Infrastructure` (file-scoped)
  - `internal sealed class AuthorizationDataSeeder(AuthorizationContext context) : IDataSeeder`
  - Method: `public async Task SeedAllAsync()`
  - Internal seeding logic (no bodies — design intent only):

  **Roles to seed** (check `context.Roles.AnyAsync(r => r.Name == name)` before insert):

  | Name |
  | --- |
  | `"user"` |
  | `"admin"` |

  **Functions to seed** (check `context.Functions.AnyAsync(f => f.Scope == scope)` before insert):

  | Scope string |
  | --- |
  | `"expense-reports:create"` |
  | `"expense-reports:read"` |
  | `"expense-reports:update"` |
  | `"expense-reports:delete"` |
  | `"expense-reports:submit"` |
  | `"expense-reports:reset"` |
  | `"expense-reports:read-all"` |
  | `"expense-reports:approve"` |
  | `"expense-reports:reject"` |
  | `"expense-items:create"` |
  | `"expense-items:update"` |
  | `"expense-items:delete"` |

  **RoleFunction rows to seed** (check `context.Set<RoleFunction>().AnyAsync(rf => rf.RoleId == roleId && rf.Scope == scope)` before insert):

  | Role | Scopes |
  | --- | --- |
  | `user` | `create`, `read`, `update`, `delete`, `submit`, `reset` (expense-reports) + `create`, `update`, `delete` (expense-items) |
  | `admin` | `read-all`, `approve`, `reject` (expense-reports) |

  - After all inserts: `await context.SaveChangesAsync()`
  - `Role` factory: `Role` does not have a public constructor or `Create()` factory visible — use EF's value-setting approach via object initializer with shadow-property access, or expose a package-internal factory. **Design decision**: add an `internal static Role Create(string name)` factory method to `Role` if one does not already exist (check before adding).
  - `Function` has no `Id` — `Scope` is the PK. Create via object initializer: `new Function { Scope = "..." }`.
  - `RoleFunction` is a plain join entity with `RoleId` and `Scope` properties — create via object initializer.

---

### Step 3: Register seeder in InfrastructureRegistration

- **Target File**: `expense-report/Modules/Authorization/Authorization/Infrastructure/InfrastructureRegistration.cs`
- **Action**: Modify
- **Design Specifications**:
  - In `AddRepositories()` (or a new private `AddSeeders()` method): `services.AddScoped<IDataSeeder, AuthorizationDataSeeder>()`

---

### Step 4: Invoke seeder from UseAuthorizationModule

- **Target File**: `expense-report/Modules/Authorization/Authorization/AuthorizationModule.cs`
- **Action**: Modify
- **Design Specifications**:
  - Current `UseAuthorizationModule` body: `app.UseMigration<AuthorizationContext>()`
  - Add after migration: resolve and invoke the seeder using the app's service provider
  - Pattern:
    ```
    using var scope = app.ApplicationServices.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
    await seeder.SeedAllAsync();
    ```
  - `UseAuthorizationModule` must become `async` OR use `.GetAwaiter().GetResult()` synchronously — prefer sync to keep the extension method signature consistent with the existing non-async pattern used across the codebase.

---

## 4. Security & Edge Cases

- **Idempotency**: every insert is guarded by an `AnyAsync()` existence check. Running on repeated startups produces zero inserts after the first run.
- **Concurrency on parallel startup**: if two instances start simultaneously, both may pass the existence check and attempt to insert. The `Role.Name` column should have a unique index and `Function.Scope` is already a PK — duplicate key exceptions from the DB are the final safety net. The seeder can wrap each insert group in a try/catch for `DbUpdateException` to handle this gracefully.
- **Role factory**: `Role` extends `AuditEntity<Guid>` — `Id` must be set. Use `Utils.GetNewGuid()` in the factory or object initializer. Do not use `Guid.NewGuid()` directly.
- **Function has no `Id`**: `Scope` is both the natural key and the PK — no `Utils.GetNewGuid()` needed.
- **Scope string drift**: if a scope string in the seeder differs by even one character from the endpoint policy name, authorization will silently fail (403). Both must use identical string literals. Recommended: add an integration test later to compare seeder strings against `ExpenseReportScopes` constants.
