# Implementation Plan — Task 8: Expense Item Commands & Validators

## 1. Technical Task Overview

Implement `AddExpenseItemCommand`, `UpdateExpenseItemCommand`, and `RemoveExpenseItemCommand` with handlers and validators. All three load the parent `ExpenseReport` (scoped by `UserId`), delegate mutation to the aggregate (which guards `Status == Draft`), and persist via `SaveReportAsync`. Items are never persisted independently.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Command/Commands/`, `Command/CommandHandlers/`
- **Shared Infrastructure Touched**: `Expense.Shared.CQRS` (`ICommand`, `ICommandHandler<T>`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: AddExpenseItemCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/AddExpenseItemCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record AddExpenseItemCommand(Guid ReportId, Guid UserId, decimal Amount, string Currency, string Category, string MerchantName, DateOnly TransactionDate) : ICommand`
  - Validator: `AddExpenseItemCommandValidator : AbstractValidator<AddExpenseItemCommand>`
    - `Amount`: `GreaterThan(0)`
    - `Currency`: `NotEmpty()`, `Length(3)` (ISO 4217)
    - `Category`: `NotEmpty()`, `MaximumLength(100)`
    - `MerchantName`: `NotEmpty()`, `MaximumLength(200)`
    - `TransactionDate`: `LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow))` — no future-dated items

---

### Step 2: AddExpenseItemCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/AddExpenseItemCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class AddExpenseItemCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<AddExpenseItemCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(command.ReportId, command.UserId, ct)` → `NotFoundException` if null
    2. `report.RecordExpense(command.Amount, command.Currency, command.Category, command.MerchantName, command.TransactionDate)` — aggregate guards `Status == Draft`, recalculates `TotalAmount`
    3. `repository.SaveReportAsync(report, ct)`

---

### Step 3: UpdateExpenseItemCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/UpdateExpenseItemCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record UpdateExpenseItemCommand(Guid ItemId, Guid ReportId, Guid UserId, decimal Amount, string Currency, string Category, string MerchantName, DateOnly TransactionDate) : ICommand`
  - Validator: `UpdateExpenseItemCommandValidator` — same field rules as `AddExpenseItemCommandValidator`

---

### Step 4: UpdateExpenseItemCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/UpdateExpenseItemCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class UpdateExpenseItemCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<UpdateExpenseItemCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(command.ReportId, command.UserId, ct)` → `NotFoundException` if null
    2. `report.CorrectExpense(command.ItemId, command.Amount, command.Currency, command.Category, command.MerchantName, command.TransactionDate)` — aggregate guards `Status == Draft`, throws `NotFoundException` if `ItemId` not found, recalculates `TotalAmount`
    3. `repository.SaveReportAsync(report, ct)`

---

### Step 5: RemoveExpenseItemCommand

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/Commands/RemoveExpenseItemCommand.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record RemoveExpenseItemCommand(Guid ItemId, Guid ReportId, Guid UserId) : ICommand`
  - No validator (all Guids)

---

### Step 6: RemoveExpenseItemCommandHandler

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Command/CommandHandlers/RemoveExpenseItemCommandHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class RemoveExpenseItemCommandHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : ICommandHandler<RemoveExpenseItemCommand>`
  - Handle logic:
    1. `repository.FindReportByIdAndUserAsync(command.ReportId, command.UserId, ct)` → `NotFoundException` if null
    2. `report.RemoveExpense(command.ItemId)` — aggregate guards `Status == Draft`, throws `NotFoundException` if `ItemId` not found, recalculates `TotalAmount`
    3. `repository.SaveReportAsync(report, ct)`

---

## 4. Security & Edge Cases

- **Items are never loaded independently**: All item operations go through the parent `ExpenseReport` aggregate. There is no direct `DbContext.ExpenseItems` query in any handler.
- **Ownership via parent**: Passing `ReportId + UserId` to `FindReportByIdAndUserAsync` ensures a user cannot mutate items on reports they don't own, even if they know the `ItemId`.
- **TotalAmount recomputation**: `RecordExpense`, `CorrectExpense`, and `RemoveExpense` each call `RecalculateTotalAmount()` on the aggregate. The updated `TotalAmount` is persisted via `SaveReportAsync` — no separate update step.
- **Future-dated items**: The validator guards `TransactionDate <= today`. This is a business rule, not a domain invariant, so it lives in FluentValidation (runs before the handler via `ValidationBehavior`).
- **Currency as label**: Currency is stored as a string (e.g., `"USD"`, `"VND"`). No conversion logic. Validated to be exactly 3 characters (ISO 4217 code length).
