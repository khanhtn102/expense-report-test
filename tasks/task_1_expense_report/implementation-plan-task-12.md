# Implementation Plan — Task 12: Define Scope Constants

## 1. Technical Task Overview

Create two public static classes (`ExpenseReportScopes`, `ExpenseItemScopes`) that enumerate all 12 scope strings as compile-time constants. These classes live in the `ExpenseReport` module's `Domain/` layer and are referenced by both the Carter endpoints (Task 14) and the ASP.NET Core policy registration (Task 14). The `Authorization` module's seeder (Task 13) uses the literal string values — not these constants — because modules must not reference each other.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Domain/` (constants only — no domain logic, no EF Core, no MediatR)
- **Shared Infrastructure Touched**: None
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: Document that scope strings in `ExpenseReportScopes` / `ExpenseItemScopes` must exactly match the `Function.Scope` values seeded by `AuthorizationDataSeeder` — any rename is a breaking change requiring a DB migration and seeder update.

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create ExpenseReportScopes

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/ExpenseReportScopes.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain` (file-scoped)
  - `public static class ExpenseReportScopes`
  - All members are `public const string`

  | Constant | Value |
  | --- | --- |
  | `Create` | `"expense-reports:create"` |
  | `Read` | `"expense-reports:read"` |
  | `Update` | `"expense-reports:update"` |
  | `Delete` | `"expense-reports:delete"` |
  | `Submit` | `"expense-reports:submit"` |
  | `Reset` | `"expense-reports:reset"` |
  | `ReadAll` | `"expense-reports:read-all"` |
  | `Approve` | `"expense-reports:approve"` |
  | `Reject` | `"expense-reports:reject"` |

---

### Step 2: Create ExpenseItemScopes

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/ExpenseItemScopes.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain` (file-scoped)
  - `public static class ExpenseItemScopes`
  - All members are `public const string`

  | Constant | Value |
  | --- | --- |
  | `Create` | `"expense-items:create"` |
  | `Update` | `"expense-items:update"` |
  | `Delete` | `"expense-items:delete"` |

---

## 4. Security & Edge Cases

- **Scope string stability**: constants must never be renamed without a coordinated DB + seeder update. Document in `DECISIONS.md`.
- **Module isolation**: `Authorization` module seeder must NOT import these classes — it uses the literal string values. The constants are for `Expense.Api` policy registration and `ExpenseReport` endpoint routes only.
- **No `All` collection**: do not add a static `IEnumerable<string> All` helper — it encourages runtime enumeration. Policy registration and seeder both enumerate the known values explicitly.
