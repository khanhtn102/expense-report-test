# Implementation Plan — Task 6: Expense Report Commands & Validators

## 1. Technical Task Overview

Implement five report-scoped commands (`Create`, `Update`, `Delete`, `Submit`, `ResetToDraft`) with their handlers and FluentValidation validators. Handlers use `ApplicationAggregateArgument<ExpenseReportContext>` plus `IExpenseReportRepository`. Ownership is enforced in every user-scoped handler via `FindReportByIdAndUserAsync`.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Command/Commands/`, `Command/CommandHandlers/`
- **Shared Infrastructure Touched**: `Expense.Shared.CQRS` (`ICommand`, `ICommand<T>`, `ICommandHandler<T>`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: CreateExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/CreateExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record CreateExpenseReportCommand(Guid UserId, string Title, string? Description) : ICommand<Guid>`
  - Validator: `CreateExpenseReportCommandValidator : AbstractValidator<CreateExpenseReportCommand>`
    - `Title`: `NotEmpty()`, `MaximumLength(200)`

---

### Step 2: CreateExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/CreateExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class CreateExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<CreateExpenseReportCommand, Guid>`
  - Handle logic:
    1. Call `ExpenseReport.Create(command.UserId, command.Title, command.Description)`
    2. Call `repository.SaveReportAsync(report, ct)`
    3. Return `report.Id`

---

### Step 3: UpdateExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/UpdateExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record UpdateExpenseReportCommand(Guid ReportId, Guid UserId, string Title, string? Description) : ICommand`
  - Validator: `UpdateExpenseReportCommandValidator`
    - `Title`: `NotEmpty()`, `MaximumLength(200)`

---

### Step 4: UpdateExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/UpdateExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class UpdateExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<UpdateExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(command.ReportId, command.UserId, ct)` → throw `NotFoundException` if null
    2. Call `report.UpdateDetails(command.Title, command.Description)` (aggregate guards `Status == Draft`)
    3. `repository.SaveReportAsync(report, ct)`

---

### Step 5: DeleteExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/DeleteExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record DeleteExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand`
  - No additional validation (IDs are non-negotiable)

---

### Step 6: DeleteExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/DeleteExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class DeleteExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<DeleteExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(command.ReportId, command.UserId, ct)` → throw `NotFoundException` if null
    2. If `report.Status != Draft` → throw `BusinessException("Only DRAFT reports can be deleted")`
    3. `repository.DeleteReportAsync(report, ct)`

---

### Step 7: SubmitExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/SubmitExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record SubmitExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand`
  - Validator: `SubmitExpenseReportCommandValidator` — cannot validate item count at this layer (needs DB); leave item-count check to the handler, not the validator

---

### Step 8: SubmitExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/SubmitExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class SubmitExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<SubmitExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(...)` → `NotFoundException` if null
    2. If `report.Items.Count == 0` → throw `BusinessException("Cannot submit a report with no expense items")`
    3. `report.Submit()` (aggregate guards `Status == Draft`)
    4. `repository.SaveReportAsync(report, ct)`

---

### Step 9: ResetExpenseReportCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/ResetExpenseReportCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ResetExpenseReportCommand(Guid ReportId, Guid UserId) : ICommand`

---

### Step 10: ResetExpenseReportCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/ResetExpenseReportCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class ResetExpenseReportCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<ResetExpenseReportCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(...)` → `NotFoundException` if null
    2. `report.ResetToDraft()` (aggregate guards `Status == Rejected`)
    3. `repository.SaveReportAsync(report, ct)`

---

## 4. Security & Edge Cases

- **Ownership**: Every handler uses `FindReportByIdAndUserAsync` — if the report exists but belongs to another user, this method returns `null` and the handler throws `NotFoundException` (not 403, to avoid resource enumeration).
- **Status guard placement**: `Submit()`, `UpdateDetails()`, `ResetToDraft()` transitions are guarded inside the aggregate; the handler adds business-rule checks that require DB context (e.g., item count for Submit).
- **`aggregateArgument` usage**: `ApplicationAggregateArgument<ExpenseReportContext>` bundles `DbContext` and `IMapper`. At this task level only `IMapper` may be used (for response mapping). The repository takes care of all DB access — handlers must not call `aggregateArgument.DbContext` directly.
- **Delete cascade**: `DeleteReportAsync` relies on EF Core cascade configured in Task 4 — no manual item deletion needed in the handler.
