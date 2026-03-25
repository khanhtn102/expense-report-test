# Implementation Plan — Task 10: Carter Endpoints

## 1. Technical Task Overview

Implement three Carter endpoint classes: `ExpenseReportEndpoints` (user CRUD + submit + reset), `ExpenseItemEndpoints` (item CRUD nested under a report), and `AdminExpenseReportEndpoints` (admin list + approve + reject). JWT `userId` is extracted from claims in each handler delegate and injected into commands/queries. Role policies are applied at the route group level.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `APIs/`
- **Shared Infrastructure Touched**: None
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: ExpenseReportEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/ExpenseReportEndpoints.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.APIs` (file-scoped)
  - `public class ExpenseReportEndpoints : CarterModule`
  - Constructor: `base("/api/expense-reports")`, `WithTags("Expense Reports")`, `IncludeInOpenApi()`
  - Routes in `AddRoutes(IEndpointRouteBuilder app)`:

    | Method | Path | Handler signature | Returns |
    |---|---|---|---|
    | `GET` | `/` | `(ISender sender, HttpContext ctx, [FromQuery] string? status)` | `Results.Ok(IReadOnlyList<ExpenseReportSummaryDto>)` |
    | `GET` | `/{id:guid}` | `(Guid id, ISender sender, HttpContext ctx)` | `Results.Ok(ExpenseReportDto)` |
    | `POST` | `/` | `(CreateExpenseReportRequest request, ISender sender, HttpContext ctx)` | `Results.Created($"/api/expense-reports/{id}", new { id })` |
    | `PUT` | `/{id:guid}` | `(Guid id, UpdateExpenseReportRequest request, ISender sender, HttpContext ctx)` | `Results.Ok()` |
    | `DELETE` | `/{id:guid}` | `(Guid id, ISender sender, HttpContext ctx)` | `Results.NoContent()` |
    | `POST` | `/{id:guid}/submit` | `(Guid id, ISender sender, HttpContext ctx)` | `Results.Ok()` |
    | `POST` | `/{id:guid}/reset` | `(Guid id, ISender sender, HttpContext ctx)` | `Results.Ok()` |

  - All routes: `.RequireAuthorization(policy => policy.RequireRole("user"))`
  - `userId` extraction pattern: `var userId = Guid.Parse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)!)`
  - Status filter parsing: `Enum.TryParse<ReportStatus>(status, ignoreCase: true, out var statusEnum) ? statusEnum : (ReportStatus?)null`

---

### Step 2: ExpenseItemEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/ExpenseItemEndpoints.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.APIs` (file-scoped)
  - `public class ExpenseItemEndpoints : CarterModule`
  - Constructor: `base("/api/expense-reports/{reportId:guid}/items")`, `WithTags("Expense Items")`, `IncludeInOpenApi()`
  - Routes:

    | Method | Path | Handler signature | Returns |
    |---|---|---|---|
    | `POST` | `/` | `(Guid reportId, AddExpenseItemRequest request, ISender sender, HttpContext ctx)` | `Results.Created(...)` with no body |
    | `PUT` | `/{itemId:guid}` | `(Guid reportId, Guid itemId, UpdateExpenseItemRequest request, ISender sender, HttpContext ctx)` | `Results.Ok()` |
    | `DELETE` | `/{itemId:guid}` | `(Guid reportId, Guid itemId, ISender sender, HttpContext ctx)` | `Results.NoContent()` |

  - All routes: `.RequireAuthorization(policy => policy.RequireRole("user"))`
  - `userId` extracted from `ctx.User` claims as above
  - Commands constructed with `reportId` from route + `userId` from claims

---

### Step 3: AdminExpenseReportEndpoints

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/APIs/AdminExpenseReportEndpoints.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.APIs` (file-scoped)
  - `public class AdminExpenseReportEndpoints : CarterModule`
  - Constructor: `base("/api/admin/expense-reports")`, `WithTags("Admin - Expense Reports")`, `IncludeInOpenApi()`
  - Routes:

    | Method | Path | Handler signature | Returns |
    |---|---|---|---|
    | `GET` | `/` | `(ISender sender, [FromQuery] string? status)` | `Results.Ok(IReadOnlyList<ExpenseReportSummaryDto>)` |
    | `GET` | `/{id:guid}` | `(Guid id, ISender sender)` | `Results.Ok(ExpenseReportDto)` |
    | `POST` | `/{id:guid}/approve` | `(Guid id, ISender sender)` | `Results.Ok()` |
    | `POST` | `/{id:guid}/reject` | `(Guid id, ISender sender)` | `Results.Ok()` |

  - All routes: `.RequireAuthorization(policy => policy.RequireRole("admin"))`
  - `GetExpenseReportByIdQuery` dispatched with `UserId = null` (admin context)
  - `ListAllExpenseReportsQuery` dispatched with optional `ReportStatus?` from query string

---

## 4. Security & Edge Cases

- **`userId` claim extraction**: Use `ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)` — the exact claim name depends on the Auth0 JWT token structure already used by the `Authorization` module. If Auth0 uses a custom claim (e.g., `sub`), align with whatever claim is set by the existing `JwtBearer` configuration in `AuthenticationRegistration.cs`.
- **`SessionValidationMiddleware`**: Validates the `X-Session-Id` header before the endpoint is reached. No session logic needed in endpoint handlers.
- **RBAC**: `"user"` role policy blocks admin endpoints at the Carter routing layer. `"admin"` role policy blocks user endpoints. A user calling `POST /api/admin/expense-reports/{id}/approve` receives `403 Forbidden`.
- **No try/catch in endpoints**: Error handling (404, 409, 400 validation) is done via global exception middleware (translates `NotFoundException` → 404, `BusinessException` → 400, `DbUpdateConcurrencyException` → 409). Endpoints return the happy path only.
- **`[FromQuery]` status filter**: Parse `status` as `ReportStatus` enum with `ignoreCase: true`. If parsing fails, treat as `null` (no filter) rather than returning 400 — a missing/invalid status filter is not an error.
