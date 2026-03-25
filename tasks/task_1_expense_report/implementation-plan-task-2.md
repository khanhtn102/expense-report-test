# Implementation Plan — Task 2: Domain Models (Aggregate + Entity + Enum)

## 1. Technical Task Overview

Implement the `ExpenseReport` aggregate root, `ExpenseItem` owned entity, and `ReportStatus` enum. All state-machine transitions (`Submit`, `Approve`, `Reject`, `ResetToDraft`) and item-management methods (`RecordExpense`, `CorrectExpense`, `RemoveExpense`) live exclusively on the aggregate. `TotalAmount` is always derived from the item list and never set externally. Zero EF Core or infrastructure references.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Domain/Models/`
- **Shared Infrastructure Touched**: `Expense.Shared.Domain` (base classes `Aggregate<T>`, `BaseEntity<T>`)
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None (state machine decision already documented in ADR-001)

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create ReportStatus enum

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Models/ReportStatus.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain.Models` (file-scoped)
  - `public enum ReportStatus { Draft, Submitted, Approved, Rejected }`

---

### Step 2: Create ExpenseItem entity

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Models/ExpenseItem.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain.Models` (file-scoped)
  - `internal sealed class ExpenseItem : BaseEntity<Guid>`
  - Private parameterless constructor
  - Properties (all `private set`):
    - `Guid ReportId`
    - `decimal Amount`
    - `string Currency`
    - `string Category`
    - `string MerchantName`
    - `DateOnly TransactionDate`
  - Internal static factory: `internal static ExpenseItem Create(Guid reportId, decimal amount, string currency, string category, string merchantName, DateOnly transactionDate)`
    - Sets `Id = Utils.GetNewGuid()` and all properties
  - Internal mutation method: `internal void Update(decimal amount, string currency, string category, string merchantName, DateOnly transactionDate)`
    - Updates all mutable fields

---

### Step 3: Create ExpenseReport aggregate

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Models/ExpenseReport.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain.Models` (file-scoped)
  - `internal sealed class ExpenseReport : Aggregate<Guid>`
  - Private parameterless constructor
  - Properties (all `private set`):
    - `Guid UserId`
    - `string Title`
    - `string? Description`
    - `ReportStatus Status`
    - `decimal TotalAmount`
    - `ICollection<ExpenseItem> Items` — backing `private List<ExpenseItem> _items = []`
  - **Factory method**: `public static ExpenseReport Create(Guid userId, string title, string? description)`
    - Sets `Id = Utils.GetNewGuid()`, `Status = ReportStatus.Draft`, `TotalAmount = 0`
  - **State transition methods** (each throws `BusinessException` on invalid transition):
    - `public void Submit()` — guard: `Status == Draft`; transition → `Submitted`
    - `public void Approve()` — guard: `Status == Submitted`; transition → `Approved`
    - `public void Reject()` — guard: `Status == Submitted`; transition → `Rejected`
    - `public void ResetToDraft()` — guard: `Status == Rejected`; transition → `Draft`
  - **Metadata mutation** (guard: `Status == Draft`):
    - `public void UpdateDetails(string title, string? description)`
  - **Item management methods** (each guards `Status == Draft`):
    - `public void RecordExpense(decimal amount, string currency, string category, string merchantName, DateOnly transactionDate)` — creates `ExpenseItem` via factory, adds to `_items`, calls `RecalculateTotalAmount()`
    - `public void CorrectExpense(Guid itemId, decimal amount, string currency, string category, string merchantName, DateOnly transactionDate)` — finds item by `itemId` (throws `NotFoundException` if not found), calls `item.Update(...)`, calls `RecalculateTotalAmount()`
    - `public void RemoveExpense(Guid itemId)` — finds item, removes from `_items`, calls `RecalculateTotalAmount()`
  - **Private helper**:
    - `private void RecalculateTotalAmount()` — `TotalAmount = _items.Sum(i => i.Amount)`

---

## 4. Security & Edge Cases

- **No EF Core**: `ExpenseItem` and `ExpenseReport` must not reference `Microsoft.EntityFrameworkCore` — verified by architecture tests.
- **Immutability**: All properties use `private set`; no public setters anywhere on domain models (Object Calisthenics rule 9).
- **Terminal state guard**: `Approve()` sets `Approved` (final state); subsequent calls to any transition method must throw `BusinessException("Report is in a terminal state")`.
- **Item not found**: `CorrectExpense` and `RemoveExpense` should throw `NotFoundException` when the item is not in `_items` — not `BusinessException`.
- **TotalAmount integrity**: `RecalculateTotalAmount()` is always called at the end of every item mutation — never patched externally.
