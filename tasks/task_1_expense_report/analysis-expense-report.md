# Analysis: Expense Report Management System

## 1. Feature Overview

Build a REST API that allows employees (`user` role) to create and manage expense reports with line-item detail, and allows managers (`admin` role) to review and approve or reject submitted reports. The system enforces a strict status state machine at the domain layer and fine-grained **scope-based RBAC** at the API layer, seeded from the first application startup.

Business value: replaces manual approval workflows with an auditable, role-protected digital flow where each action is tied to an explicit permission scope.

---

## 2. Scope Boundaries

### INCLUDED
- JWT-based signup and login for `user` and `admin` roles.
- `ExpenseReport` CRUD scoped to the owning user; delete only in `DRAFT`.
- `ExpenseItem` CRUD gated on parent report being in `DRAFT`.
- `total_amount` on `ExpenseReport` is auto-computed (sum of items) inside the aggregate whenever items change.
- Status transitions enforced at domain layer:
  - `DRAFT → SUBMITTED` (user submits)
  - `SUBMITTED → APPROVED` (admin approves)
  - `SUBMITTED → REJECTED` (admin rejects)
  - `REJECTED → DRAFT` (user resets to draft to re-edit and re-submit)
- User: list own reports filterable by status.
- Admin: list all reports across all users, filterable by status; approve / reject a submitted report.
- `ExpenseItem` cascade-deletes with its parent report.
- **Scope constants**: static string catalog (`ExpenseReportScopes`, `ExpenseItemScopes`) derived from the state machine and CRUD operations.
- **Scope-based authorization**: each endpoint route is protected by a named ASP.NET Core policy keyed on its scope constant.
- **Data seeder**: `IDataSeeder` implementation in the `Authorization` module seeds `Role`, `Function`, and `RoleFunction` rows on first startup; idempotent.

### EXCLUDED
- Email / push notifications on status change.
- Pagination (not specified in requirements).
- Multi-currency conversion (amounts stored as-is; currency is a label).
- Report PDF / CSV export.
- Soft delete beyond the DRAFT restriction (hard delete only).
- Bulk approve / reject operations.
- Audit history log of who changed status and when.
- Dynamic scope management UI (scopes are static constants, seeded once).

---

## 3. High-Level Flow Diagram

```mermaid
sequenceDiagram
    participant C as Client
    participant API as Carter Endpoint
    participant AUTH as ASP.NET Authorization Policy
    participant MED as MediatR
    participant H as Command/Query Handler
    participant AGG as ExpenseReport Aggregate
    participant DB as SQL Server

    C->>API: POST /api/expense-reports [Bearer + X-Session-Id]
    API->>AUTH: RequireAuthorization("expense-reports:create")
    AUTH-->>API: 403 Forbidden if scope claim missing
    API->>MED: CreateExpenseReportCommand
    MED->>H: Handle
    H->>AGG: ExpenseReport.Create(userId, title, desc)
    H->>DB: Insert
    API-->>C: 201 Created

    C->>API: POST /api/expense-reports/{id}/submit
    API->>AUTH: RequireAuthorization("expense-reports:submit")
    AUTH-->>API: 403 if scope missing
    API->>MED: SubmitExpenseReportCommand
    MED->>H: Handle
    H->>DB: Load report (ownership check)
    H->>AGG: report.Submit()
    Note over AGG: guard: DRAFT→SUBMITTED
    H->>DB: Save
    API-->>C: 200 OK

    C->>API: POST /api/admin/expense-reports/{id}/approve
    API->>AUTH: RequireAuthorization("expense-reports:approve")
    AUTH-->>API: 403 if scope missing
    API->>MED: ApproveExpenseReportCommand
    MED->>H: Handle
    H->>AGG: report.Approve()
    Note over AGG: guard: SUBMITTED→APPROVED (final)
    H->>DB: Save
    API-->>C: 200 OK
```

### State Machine — Mapped to Scopes

```mermaid
stateDiagram-v2
    [*] --> DRAFT: Create [expense-reports:create]
    DRAFT --> SUBMITTED: Submit [expense-reports:submit]
    SUBMITTED --> APPROVED: Approve (admin) [expense-reports:approve]
    SUBMITTED --> REJECTED: Reject (admin) [expense-reports:reject]
    REJECTED --> DRAFT: ResetToDraft [expense-reports:reset]
    DRAFT --> [*]: Delete [expense-reports:delete]
```

---

## 4. Key Technical Changes

### New Module: `ExpenseReport`

Self-contained classlib under `expense-report/Modules/ExpenseReport/ExpenseReport/`.

#### DB Schema (`expense_report`)

| Table | Key Columns |
|---|---|
| `ExpenseReports` | `Id`, `UserId`, `Title`, `Description`, `Status`, `TotalAmount`, `RowVersion`, `CreatedAt`, `UpdatedAt`, `IsDeleted` |
| `ExpenseItems` | `Id`, `ReportId` (FK cascade), `Amount`, `Currency`, `Category`, `MerchantName`, `TransactionDate`, `CreatedAt` |
| `OutboxMessages` | Shared outbox pattern |

#### Scope Catalog — seeded into `authorization` schema

| Scope constant | Scope string | Role | Endpoint |
| --- | --- | --- | --- |
| `ExpenseReportScopes.Create` | `expense-reports:create` | `user` | POST /api/expense-reports |
| `ExpenseReportScopes.Read` | `expense-reports:read` | `user` | GET /api/expense-reports, GET /{id} |
| `ExpenseReportScopes.Update` | `expense-reports:update` | `user` | PUT /api/expense-reports/{id} |
| `ExpenseReportScopes.Delete` | `expense-reports:delete` | `user` | DELETE /api/expense-reports/{id} |
| `ExpenseReportScopes.Submit` | `expense-reports:submit` | `user` | POST /{id}/submit |
| `ExpenseReportScopes.Reset` | `expense-reports:reset` | `user` | POST /{id}/reset |
| `ExpenseItemScopes.Create` | `expense-items:create` | `user` | POST /{reportId}/items |
| `ExpenseItemScopes.Update` | `expense-items:update` | `user` | PUT /{reportId}/items/{itemId} |
| `ExpenseItemScopes.Delete` | `expense-items:delete` | `user` | DELETE /{reportId}/items/{itemId} |
| `ExpenseReportScopes.ReadAll` | `expense-reports:read-all` | `admin` | GET /api/admin/expense-reports |
| `ExpenseReportScopes.Approve` | `expense-reports:approve` | `admin` | POST /admin/{id}/approve |
| `ExpenseReportScopes.Reject` | `expense-reports:reject` | `admin` | POST /admin/{id}/reject |

#### Data Seeder (`Authorization` module)

- Implements `IDataSeeder` from `Expense.Shared.Data.Seed`.
- Inserts 2 `Role` rows (`user`, `admin`), 12 `Function` rows (one per scope string), 12 `RoleFunction` join rows.
- Called from `UseAuthorizationModule()` after `UseMigration<AuthorizationContext>()`.
- Idempotent: `Any()` check before each insert; unique DB constraints enforce correctness.

#### Authorization Policies (`Expense.Api`)

- One named ASP.NET Core policy per scope string, registered at startup.
- Policy requirement: JWT `scope` claim must contain the required scope value.
- Registered via `AddExpenseReportScopePolicies()` extension on `IServiceCollection`.
- Endpoints call `.RequireAuthorization(ExpenseReportScopes.Create)` etc.

#### Application Layer

All commands and queries are unchanged — RBAC is enforced at the endpoint layer only.

#### API Layer

Every route in all three Carter endpoint classes uses `.RequireAuthorization(<scope constant>)` instead of the generic role check.

---

## 5. Design & Risk Considerations

### Security

- **Scope claim source**: JWT `scope` claim (space-separated) must contain the user's granted scopes. Auth0 must be configured via an Action that injects scopes from the `RoleFunction` mapping.
- **Double-layer protection**: endpoint policy (scope) + handler ownership check (`FindReportByIdAndUserAsync`) — defense in depth.
- **403 vs 404**: scope failures return 403; ownership failures return 404 (no resource enumeration).

### Backward Compatibility

- New `expense_report` schema is isolated.
- Scope policies are additive; no existing `Authorization` module endpoints are changed.
- `/api/auth/scopes` continues to work as before.

### Performance

- Scope check is against JWT claims (in-memory, zero DB calls per request).
- Seeder only runs DB writes on first startup; subsequent runs exit early at the existence check.

### Edge Cases

| Edge Case | Mitigation |
|---|---|
| Concurrent approve + reject on same `SUBMITTED` report | `RowVersion` optimistic concurrency — second writer gets 409. |
| User submits report with zero items | Handler guards `items.Count > 0`; throws `BusinessException`. |
| User without `expense-reports:submit` scope calls submit | `.RequireAuthorization` returns 403 before the handler is reached. |
| Seeder race on parallel startup instances | `Any()` check + unique DB constraints enforce idempotency under concurrency. |
| Admin rejects an already-approved report | `report.Reject()` domain guard throws `BusinessException`. |
| Scope claim missing from JWT | Policy handler returns 403. Auth0 Action configuration must be validated at deployment. |

---

## 6. Implementation Strategy

### Phase 1 — Module Skeleton & DB Schema
Create `ExpenseReport` module project, `ExpenseReportContext`, EF model builders, `OutboxMessages`, repository interfaces, `Init` migration.

### Phase 2 — Domain Logic
`ExpenseReport` aggregate, `ExpenseItem` entity, `ReportStatus` enum, all state-machine transitions, `TotalAmount` recomputation.

### Phase 3 — Application Layer
All commands + validators, query handlers, AutoMapper profiles, DTOs.

### Phase 4 — Infrastructure
Repository implementation, `InfrastructureRegistration`, design-time factory.

### Phase 5 — API & Program.cs Registration

Carter endpoint classes (temporary role-based auth), module assembly wiring in `Program.cs`.

### Phase 6 — RBAC Seeding & Scope Enforcement
Scope constants, `IDataSeeder` implementation in `Authorization` module, scope authorization policy registration, update all endpoint routes to scope-based authorization.
