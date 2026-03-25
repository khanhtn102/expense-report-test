# Implementation Plan — Task 9: Query Handlers & DTOs

## 1. Technical Task Overview

Implement three queries (`GetExpenseReportById`, `ListExpenseReportsByUser`, `ListAllExpenseReports`) with handlers, AutoMapper profiles, and request/response DTOs. Ownership is enforced in `GetExpenseReportByIdQuery` for non-admin callers via `FindReportByIdAndUserAsync`. Admin list query uses `FindReportByIdAsync` (unscoped).

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Query/Queries/`, `Query/QueryHandlers/`, `Domain/Dtos/`, `Domain/Dtos/Requests/`
- **Shared Infrastructure Touched**: `Expense.Shared.CQRS` (`IQuery<T>`, `IQueryHandler<T,R>`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Response DTOs

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/ExpenseItemDto.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ExpenseItemDto(Guid Id, decimal Amount, string Currency, string Category, string MerchantName, DateOnly TransactionDate)`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/ExpenseReportDto.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ExpenseReportDto(Guid Id, Guid UserId, string Title, string? Description, string Status, decimal TotalAmount, IReadOnlyList<ExpenseItemDto> Items)`
  - `Status` is mapped as `string` (the enum name) for API consumers

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/ExpenseReportSummaryDto.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ExpenseReportSummaryDto(Guid Id, Guid UserId, string Title, string Status, decimal TotalAmount)`
  - Used for list endpoints — no `Items` collection to avoid N+1 on summaries

---

### Step 2: Request DTOs (for Carter binding)

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/Requests/CreateExpenseReportRequest.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record CreateExpenseReportRequest(string Title, string? Description)`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/Requests/UpdateExpenseReportRequest.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record UpdateExpenseReportRequest(string Title, string? Description)`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/Requests/AddExpenseItemRequest.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record AddExpenseItemRequest(decimal Amount, string Currency, string Category, string MerchantName, DateOnly TransactionDate)`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Dtos/Requests/UpdateExpenseItemRequest.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record UpdateExpenseItemRequest(decimal Amount, string Currency, string Category, string MerchantName, DateOnly TransactionDate)`

---

### Step 3: AutoMapper profile

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/AutoMapperExpenseReportProfile.cs`
- **Action**: Create
- **Design Specifications**:
  - `public sealed class AutoMapperExpenseReportProfile : Profile`
  - Mappings:
    - `ExpenseItem` → `ExpenseItemDto`: all properties by convention (names match)
    - `ExpenseReport` → `ExpenseReportDto`: all properties; `Status` mapped as `r.Status.ToString()`
    - `ExpenseReport` → `ExpenseReportSummaryDto`: subset of properties; no `Items` mapping

---

### Step 4: GetExpenseReportByIdQuery

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/Queries/GetExpenseReportByIdQuery.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record GetExpenseReportByIdQuery(Guid ReportId, Guid? UserId) : IQuery<ExpenseReportDto>`
  - `UserId` is nullable — `null` signals an admin caller (no ownership check)

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/QueryHandlers/GetExpenseReportByIdQueryHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class GetExpenseReportByIdQueryHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : IQueryHandler<GetExpenseReportByIdQuery, ExpenseReportDto>`
  - Handle logic:
    1. If `query.UserId != null` → `repository.FindReportByIdAndUserAsync(query.ReportId, query.UserId.Value, ct)` → `NotFoundException` if null
    2. If `query.UserId == null` → `repository.FindReportByIdAsync(query.ReportId, ct)` → `NotFoundException` if null
    3. Map `report` → `ExpenseReportDto` via `aggregateArgument.Mapper.Map<ExpenseReportDto>(report)`
    4. Return dto

---

### Step 5: ListExpenseReportsByUserQuery

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/Queries/ListExpenseReportsByUserQuery.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ListExpenseReportsByUserQuery(Guid UserId, ReportStatus? Status) : IQuery<IReadOnlyList<ExpenseReportSummaryDto>>`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/QueryHandlers/ListExpenseReportsByUserQueryHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class ListExpenseReportsByUserQueryHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : IQueryHandler<ListExpenseReportsByUserQuery, IReadOnlyList<ExpenseReportSummaryDto>>`
  - Handle logic:
    1. `repository.ListReportsByUserAsync(query.UserId, query.Status, ct)`
    2. Map `IReadOnlyList<ExpenseReport>` → `IReadOnlyList<ExpenseReportSummaryDto>` via AutoMapper
    3. Return list (never `null` — return empty list if no results)

---

### Step 6: ListAllExpenseReportsQuery

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/Queries/ListAllExpenseReportsQuery.cs`
- **Action**: Create
- **Design Specifications**:
  - `public record ListAllExpenseReportsQuery(ReportStatus? Status) : IQuery<IReadOnlyList<ExpenseReportSummaryDto>>`

---

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Query/QueryHandlers/ListAllExpenseReportsQueryHandler.cs`
- **Action**: Create
- **Design Specifications**:
  - `internal sealed class ListAllExpenseReportsQueryHandler(ApplicationAggregateArgument<ExpenseReportContext> aggregateArgument, IExpenseReportRepository repository) : IQueryHandler<ListAllExpenseReportsQuery, IReadOnlyList<ExpenseReportSummaryDto>>`
  - Handle logic:
    1. `repository.ListAllReportsAsync(query.Status, ct)`
    2. Map to `IReadOnlyList<ExpenseReportSummaryDto>`
    3. Return list

---

## 4. Security & Edge Cases

- **Admin vs user query discrimination**: `GetExpenseReportByIdQuery` uses nullable `UserId` to signal admin vs user context. The Carter endpoint sets `UserId = null` for admin callers and `UserId = <jwt claim>` for regular users.
- **`ExpenseReportSummaryDto` on list endpoints**: Does not include `Items` — avoids loading item collections when only summaries are needed. For list queries, the repository can omit `.Include(r => r.Items)` for performance.
- **Empty collections**: List handlers must return an empty `IReadOnlyList<T>` (never `null`) per API rule conventions.
- **AutoMapper `Status` mapping**: `ReportStatus` enum → `string` via `.ToString()` in the profile — consumers get `"Draft"`, `"Submitted"`, etc. rather than integer values.
