# Implementation Plan — Task 7: Admin Commands (Approve / Reject)

## 1. Technical Task Overview

Implement `ApproveExpenseReportCommand` and `RejectExpenseReportCommand` with handlers. These commands are admin-only, do not scope by `UserId`, and use `FindReportByIdAsync` (unscoped). The aggregate enforces transition guards; the handler has no extra business-rule checks beyond the aggregate.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Command/Commands/`, `Command/CommandHandlers/`
- **Shared Infrastructure Touched**: `Expense.Shared.CQRS` (`ICommand`, `ICommandHandler<T>`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: ApproveExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/ApproveExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ApproveExpenseReportCommand(Guid ReportId) : ICommand`
  - No validator needed (single Guid parameter; validation is domain-level)

---

### Step 2: ApproveExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/ApproveExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class ApproveExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<ApproveExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAsync(command.ReportId, ct)` → throw `NotFoundException` if null
    2. `report.Approve()` — aggregate guard: `Status == Submitted`; throws `BusinessException` otherwise
    3. `repository.SaveReportAsync(report, ct)`

---

### Step 3: RejectExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/RejectExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record RejectExpenseReportCommand(Guid ReportId) : ICommand`
  - No validator needed

---

### Step 4: RejectExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/RejectExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class RejectExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<RejectExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAsync(command.ReportId, ct)` → throw `NotFoundException` if null
    2. `report.Reject()` — aggregate guard: `Status == Submitted`; throws `BusinessException` otherwise
    3. `repository.SaveReportAsync(report, ct)`

---

## 4. Security & Edge Cases

- **RBAC enforcement location**: These command handlers do NOT check the caller's role — that check happens in the Carter endpoint via `.RequireAuthorization(policy => policy.RequireRole("admin"))`. The handler assumes it is only dispatched by an authorized admin.
- **No `UserId` in command**: Admin commands are intentionally userId-free. This means a rogue caller who bypasses the endpoint role check would be able to approve/reject any report. The defense is entirely at the endpoint layer — this is acceptable for an internal API.
- **Concurrency (approve vs reject race)**: Both handlers call `SaveReportAsync` which triggers EF's optimistic concurrency check via `RowVersion`. If two admins concurrently approve and reject the same report, the second save throws `DbUpdateConcurrencyException` → surfaced as HTTP 409.
- **Terminal state**: `Approved` is terminal. `report.Approve()` called on an already-`Approved` report throws `BusinessException` from the aggregate — no extra handler check needed.
