# Task Breakdown: Expense Report Management System

---

### Task 1: Scaffold ExpenseReport Module Project
- **Summary**: Create the `Modules/ExpenseReport/ExpenseReport/` classlib project, add `Expense.Shared` project reference, and create the `ExpenseReportModule.cs` with stub `AddExpenseReportModule` / `UseExpenseReportModule` extension methods.
- **Deliverable**: `ExpenseReport.csproj` + `ExpenseReportModule.cs` compiling in solution; project referenced by `Expense.Api.csproj`.
- **Dependencies**: None
- **Acceptance Criteria**:
  - Given the solution is built, When `dotnet build` runs, Then `ExpenseReport` project compiles with zero errors.
  - Given `Program.cs` calls `AddExpenseReportModule()` and `UseExpenseReportModule()`, When the API starts, Then no startup exception is thrown.

---

### Task 2: Implement Domain Models (Aggregate + Entity + Enum)
- **Summary**: Implement the `ExpenseReport` aggregate root (with `static Create()` factory, all state-machine transition methods, and `TotalAmount` recomputation), the `ExpenseItem` entity, and the `ReportStatus` enum.
- **Deliverable**: `Domain/Models/ExpenseReport.cs`, `Domain/Models/ExpenseItem.cs`, `Domain/Models/ReportStatus.cs` — all domain invariants enforced, no EF Core references.
- **Dependencies**: Task 1
- **Acceptance Criteria**:
  - Given a new `ExpenseReport`, When `Create()` is called, Then `Status == Draft` and `TotalAmount == 0`.
  - Given a `DRAFT` report, When `Submit()` is called, Then `Status == Submitted`.
  - Given a non-`DRAFT` report, When `Submit()` is called, Then a `BusinessException` is thrown.
  - Given a `SUBMITTED` report, When `Approve()` is called, Then `Status == Approved`.
  - Given a `SUBMITTED` report, When `Reject()` is called, Then `Status == Rejected`.
  - Given a `REJECTED` report, When `ResetToDraft()` is called, Then `Status == Draft`.
  - Given an `APPROVED` report, When any transition method is called, Then a `BusinessException` is thrown.
  - Given a `DRAFT` report with items, When `RecordExpense(item)` is called, Then `TotalAmount` reflects the updated sum.
  - Given a non-`DRAFT` report, When `RecordExpense()` is called, Then a `BusinessException` is thrown.

---

### Task 3: Define Repository Interfaces
- **Summary**: Define `IExpenseReportRepository` in `Domain/Repositories/` with business-intent methods covering all query and persistence needs.
- **Deliverable**: `Domain/Repositories/IExpenseReportRepository.cs` with methods: `FindReportByIdAsync`, `FindReportByIdAndUserAsync`, `ListReportsByUserAsync`, `ListAllReportsAsync`, `SaveReportAsync`, `DeleteReportAsync`.
- **Dependencies**: Task 2
- **Acceptance Criteria**:
  - Given the interface definition, When it is reviewed, Then all method signatures use `CancellationToken`, return `Task<T>`, and use domain-language names (no generic CRUD verbs).
  - Given the interface, When Domain/Application layers reference it, Then no EF Core types appear in signatures.

---

### Task 4: Implement DbContext, EF Model Builders & Migration
- **Summary**: Create `ExpenseReportContext` (internal, `expense_report` schema), EF model builders for `ExpenseReport` and `ExpenseItem`, configure `OutboxMessages`, and generate the initial EF Core migration.
- **Deliverable**: `Infrastructure/ExpenseReportContext.cs`, `Infrastructure/ModelBuilders/` (2 builders), `Migrations/` folder with `Init` migration applied against a local DB.
- **Dependencies**: Task 3
- **Acceptance Criteria**:
  - Given the migration, When `dotnet ef database update` runs, Then `expense_report.ExpenseReports`, `expense_report.ExpenseItems`, and `expense_report.OutboxMessages` tables are created.
  - Given `ExpenseItems`, When a parent `ExpenseReport` is deleted, Then cascade delete removes all child items.
  - Given `ExpenseReport`, When two concurrent updates conflict, Then `RowVersion` / `ConcurrencyToken` triggers an `OptimisticConcurrencyException`.

---

### Task 5: Implement InfrastructureRegistration & Repository
- **Summary**: Implement `InfrastructureRegistration.cs` following the existing Authorization module pattern (interceptors → DbContext → `ApplicationAggregateArgument` → outbox processor), and implement `ExpenseReportRepository` in `Infrastructure/Repositories/`.
- **Deliverable**: `Infrastructure/InfrastructureRegistration.cs` + `Infrastructure/Repositories/ExpenseReportRepository.cs`.
- **Dependencies**: Task 4
- **Acceptance Criteria**:
  - Given the module is registered, When `AddExpenseReportModule()` runs, Then `ExpenseReportContext` and `IExpenseReportRepository` are resolvable from DI.
  - Given a saved `ExpenseReport`, When `FindReportByIdAsync` is called, Then the report and its items are returned.

---

### Task 6: Implement Expense Report Commands & Validators
- **Summary**: Implement the full set of report-scoped commands and their handlers: `Create`, `Update`, `Delete`, `Submit`, `ResetToDraft`, plus FluentValidation validators for each command.
- **Deliverable**: `Command/Commands/` (5 command records) + `Command/CommandHandlers/` (5 handlers) + validators.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given a valid `CreateExpenseReportCommand`, When dispatched, Then a new report is persisted in `DRAFT` state and its `Id` is returned.
  - Given `UpdateExpenseReportCommand` for a `SUBMITTED` report, When dispatched, Then a `BusinessException` is thrown.
  - Given `DeleteExpenseReportCommand` for a `DRAFT` report owned by the user, When dispatched, Then the report and all items are deleted.
  - Given `DeleteExpenseReportCommand` for a report not owned by the requesting user, When dispatched, Then `NotFoundException` is thrown.
  - Given `SubmitExpenseReportCommand` for a report with zero items, When dispatched, Then a `ValidationException` is thrown before the handler executes.
  - Given `ResetToDraftCommand` for a `REJECTED` report, When dispatched, Then `Status == Draft`.

---

### Task 7: Implement Admin Commands (Approve / Reject)
- **Summary**: Implement `ApproveExpenseReportCommand` and `RejectExpenseReportCommand` with handlers; these commands do not scope by `userId` (admin sees all reports).
- **Deliverable**: 2 command records + 2 handlers in `Command/`.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given a `SUBMITTED` report, When `ApproveExpenseReportCommand` is dispatched, Then `Status == Approved`.
  - Given a `SUBMITTED` report, When `RejectExpenseReportCommand` is dispatched, Then `Status == Rejected`.
  - Given an `APPROVED` report, When `ApproveExpenseReportCommand` is dispatched again, Then `BusinessException` is thrown.
  - Given a `DRAFT` report, When `RejectExpenseReportCommand` is dispatched, Then `BusinessException` is thrown.

---

### Task 8: Implement Expense Item Commands & Validators
- **Summary**: Implement `AddExpenseItem`, `UpdateExpenseItem`, and `RemoveExpenseItem` commands with handlers and validators; all three must verify the parent report is in `DRAFT` and owned by the requesting user.
- **Deliverable**: 3 command records + 3 handlers in `Command/`.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given a `DRAFT` report, When `AddExpenseItemCommand` is dispatched, Then the item is persisted and `TotalAmount` reflects the new sum.
  - Given a `SUBMITTED` report, When `AddExpenseItemCommand` is dispatched, Then `BusinessException` is thrown.
  - Given an item on a report not owned by the user, When `UpdateExpenseItemCommand` is dispatched, Then `NotFoundException` is thrown.
  - Given `RemoveExpenseItemCommand`, When the item is removed, Then `TotalAmount` on the parent report is updated.

---

### Task 9: Implement Query Handlers & DTOs
- **Summary**: Implement `GetExpenseReportByIdQuery`, `ListExpenseReportsByUserQuery`, and `ListAllExpenseReportsQuery` handlers with AutoMapper profiles and response DTOs.
- **Deliverable**: `Query/Queries/` (3 records) + `Query/QueryHandlers/` (3 handlers) + `Domain/Dtos/` (DTOs) + `AutoMapperExpenseReportProfile.cs`.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given an existing report, When `GetExpenseReportByIdQuery` is dispatched by the owner, Then the response includes report fields and the list of items.
  - Given a report owned by another user, When `GetExpenseReportByIdQuery` is dispatched by a non-admin user, Then `NotFoundException` is thrown.
  - Given `ListExpenseReportsByUserQuery` with `status = Submitted`, When dispatched, Then only `SUBMITTED` reports for that user are returned.
  - Given `ListAllExpenseReportsQuery`, When dispatched without a status filter, Then all reports across all users are returned.

---

### Task 10: Implement Carter Endpoints
- **Summary**: Implement `ExpenseReportEndpoints`, `ExpenseItemEndpoints`, and `AdminExpenseReportEndpoints` Carter modules; extract `userId` and `role` from JWT claims; apply appropriate authorization policies.
- **Deliverable**: `APIs/ExpenseReportEndpoints.cs`, `APIs/ExpenseItemEndpoints.cs`, `APIs/AdminExpenseReportEndpoints.cs`.
- **Dependencies**: Task 6, Task 7, Task 8, Task 9
- **Acceptance Criteria**:
  - Given an unauthenticated request, When any expense endpoint is called, Then `401 Unauthorized` is returned.
  - Given a `user` role JWT, When `POST /api/admin/expense-reports/{id}/approve` is called, Then `403 Forbidden` is returned.
  - Given a valid `user` JWT, When `POST /api/expense-reports` is called with valid body, Then `201 Created` is returned with the new report's `id`.
  - Given `GET /api/expense-reports?status=submitted`, When called by the owning user, Then only their `SUBMITTED` reports are returned.
  - Given `POST /api/expense-reports/{id}/submit` with a zero-item report, When called, Then `400 Bad Request` is returned with validation error.

---

### Task 11: Register Module in Program.cs & Validate Integration
- **Summary**: Add the `ExpenseReport` assembly to the three `WithAssemblies` calls in `Program.cs`, call `AddExpenseReportModule()` / `UseExpenseReportModule()`, add the `ProjectReference` to `Expense.Api.csproj`, and verify end-to-end startup.
- **Deliverable**: Updated `Program.cs` and `Expense.Api.csproj`; API starts cleanly and migrations apply on boot.
- **Dependencies**: Task 10
- **Acceptance Criteria**:
  - Given all configuration keys present, When `dotnet run` starts the API, Then no startup exception is thrown and Swagger lists all expense endpoints.
  - Given `UseExpenseReportModule()` is called, When the API starts, Then the `expense_report` schema migrations are applied automatically.

---

## Dependency Graph

```
Task 1 (Scaffold Module)
  └── Task 2 (Domain Models)
        └── Task 3 (Repository Interfaces)
              └── Task 4 (DbContext + Migration)
                    └── Task 5 (InfrastructureRegistration + Repository)
                          ├── Task 6 (Report Commands)      ─┐
                          ├── Task 7 (Admin Commands)        ├── Task 10 (Carter Endpoints)
                          ├── Task 8 (Item Commands)         │         └── Task 11 (Program.cs)
                          └── Task 9 (Query Handlers)       ─┘
```

---

### Task 12: Define Scope Constants

- **Summary**: Create a static scope constants class (`ExpenseReportScopes`, `ExpenseItemScopes`) in the `ExpenseReport` module's `Domain/` layer, enumerating all 12 scope strings derived from the state machine and CRUD operations.
- **Deliverable**: `Domain/ExpenseReportScopes.cs` and `Domain/ExpenseItemScopes.cs` — compile-time constants referenced by endpoints and policy registration.
- **Dependencies**: Task 1
- **Acceptance Criteria**:
  - Given the constants file, When reviewed, Then every state-machine transition and CRUD operation maps to exactly one scope string.
  - Given a scope constant value (e.g. `ExpenseReportScopes.Approve`), When read, Then it equals `"expense-reports:approve"`.
  - Given the constants, When compared against the `authorization` schema seed data, Then every constant has a matching `Function` row.

---

### Task 13: Implement Data Seeder for Roles, Functions, and Scopes

- **Summary**: Implement `IDataSeeder` in the `Authorization` module that idempotently inserts 2 `Role` rows (`user`, `admin`), 12 `Function` rows (one per scope constant), and 12 `RoleFunction` join rows; wire it into `UseAuthorizationModule()`.
- **Deliverable**: `Authorization/Infrastructure/AuthorizationDataSeeder.cs` invoked on startup; `authorization` schema tables populated on first run.
- **Dependencies**: Task 12
- **Acceptance Criteria**:
  - Given an empty `authorization` schema, When the API starts, Then `Role`, `Function`, and `RoleFunction` tables contain the expected seed rows.
  - Given the API starts a second time, When the seeder runs again, Then no duplicate rows are inserted and no exception is thrown.
  - Given the `user` role, When its `RoleFunction` rows are queried, Then it has exactly 9 scopes (all user-facing operations).
  - Given the `admin` role, When its `RoleFunction` rows are queried, Then it has exactly 3 scopes (`read-all`, `approve`, `reject`).

---

### Task 14: Register Scope Policies and Apply to All Endpoints

- **Summary**: Register one named ASP.NET Core authorization policy per scope constant in `Program.cs` (each requiring the matching `scope` JWT claim), then replace all `.RequireAuthorization(p => p.RequireRole(...))` calls in the three Carter endpoint classes with `.RequireAuthorization(<ScopeConstant>)`.
- **Deliverable**: `Expense.Api` policy registration extension + all 12 endpoint routes updated to scope-based authorization.
- **Dependencies**: Task 12, Task 13
- **Acceptance Criteria**:
  - Given a JWT without `expense-reports:create` scope, When `POST /api/expense-reports` is called, Then `403 Forbidden` is returned.
  - Given a JWT with `expense-reports:create` scope, When `POST /api/expense-reports` is called with valid body, Then `201 Created` is returned.
  - Given a `user` JWT (no `expense-reports:approve` scope), When `POST /api/admin/expense-reports/{id}/approve` is called, Then `403 Forbidden` is returned.
  - Given an `admin` JWT (has `expense-reports:approve` scope), When `POST /api/admin/expense-reports/{id}/approve` is called on a `SUBMITTED` report, Then `200 OK` is returned.
  - Given the policy registration, When the solution builds, Then all 12 scope constants resolve to registered policy names without runtime `InvalidOperationException`.

---

## Full Dependency Graph (Tasks 1–14)

```
Task 1 (Scaffold Module)
  └── Task 2 (Domain Models)
        └── Task 3 (Repository Interfaces)
              └── Task 4 (DbContext + Migration)
                    └── Task 5 (InfrastructureRegistration + Repository)
                          ├── Task 6 (Report Commands)      ─┐
                          ├── Task 7 (Admin Commands)        ├── Task 10 (Carter Endpoints)
                          ├── Task 8 (Item Commands)         │         └── Task 11 (Program.cs) ─┐
                          └── Task 9 (Query Handlers)       ─┘                                   │
                                                                                                  ▼
Task 1 ──► Task 12 (Scope Constants) ──► Task 13 (Data Seeder) ──► Task 14 (Policies + Endpoints)
                                                                    ▲
                                                              Task 11 ─┘
```

### Parallelizable Groups

| Group | Tasks | Notes |
| --- | --- | --- |
| Group A | 1 | Must complete first |
| Group B | 2 | Depends on 1 |
| Group C | 3 | Depends on 2 |
| Group D | 4 | Depends on 3 |
| Group E | 5 | Depends on 4 |
| Group F | 6, 7, 8, 9 | All depend on 5, can run in parallel |
| Group G | 10 | Depends on 6, 7, 8, 9 |
| Group H | 11 | Depends on 10 |
| Group I | 12 | Can start after Task 1; runs in parallel with 2–11 |
| Group J | 13 | Depends on 12 |
| Group K | 14 | Depends on 11 and 13 |
