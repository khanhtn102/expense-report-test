---
description: Domain-Driven Design principles for the expense-report bounded context
paths:
  - "expense-report/Modules/**/*.cs"
---

# Domain-Driven Design

## Aggregates

- Aggregates are the consistency boundary; they map 1:1 to business concepts and database tables.
- **Always use a static factory method** (`ExpenseReport.Create(...)`) — never a public constructor.
- Private or protected constructor only; enforce factory method usage.
- No navigation properties to *other* aggregates (e.g., `ExpenseReport` must not hold a `User` object — use `UserId` instead).
- Use private fields; expose state only via business methods that enforce invariants.
- An aggregate must not contain another aggregate root.
- Aggregates in this project may extend `Expense.Shared`'s `Aggregate` base class if it provides auditing/domain event infrastructure — verify before inheriting.

```csharp
// Correct
public sealed class ExpenseReport
{
    private readonly List<ExpenseItem> _items = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public ReportStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }

    private ExpenseReport() { }

    public static ExpenseReport Create(Guid userId, string title, string? description)
    {
        // validate, set initial state (DRAFT), raise domain event if needed
    }

    public void Submit() { /* guard: Status == DRAFT; transition to SUBMITTED */ }
    public void Approve() { /* guard: Status == SUBMITTED; transition to APPROVED */ }
    public void Reject() { /* guard: Status == SUBMITTED; transition to REJECTED */ }
    public void AddItem(ExpenseItem item) { /* guard: Status == DRAFT; recalculate TotalAmount */ }
}
```

## Entities

- Entities are owned by an aggregate root; never instantiated independently.
- Created via a factory method on the aggregate root, not via `new`.
- Private/protected constructors; no public setters.
- Lifecycle managed by the aggregate.

## Value Objects

- Immutable; defined only by their attributes; no identity.
- Implement value equality (override `Equals` and `GetHashCode`, or use `record`).
- Use for concepts like `Money`, `Currency`, `Category` if they carry validation logic.

```csharp
// Correct — value object as record
public sealed record Money(decimal Amount, string Currency)
{
    public Money
    {
        if (Amount < 0) throw new ArgumentOutOfRangeException(nameof(Amount), "Amount cannot be negative");
        if (string.IsNullOrWhiteSpace(Currency)) throw new ArgumentException("Currency is required", nameof(Currency));
    }
}
```

## Repositories

- Define interfaces in `Domain/Repositories/` for aggregate roots only — not for entities or value objects.
- Expose business-intent methods, not generic CRUD:

```csharp
// Correct
public interface IExpenseReportRepository
{
    Task<ExpenseReport?> FindReportByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ExpenseReport>> ListReportsByUserAsync(Guid userId, ReportStatus? status, CancellationToken ct);
    Task SaveReportAsync(ExpenseReport report, CancellationToken ct);
}

// Wrong — avoid generic CRUD names
Task CreateAsync(ExpenseReport report, CancellationToken ct);
Task UpdateAsync(ExpenseReport report, CancellationToken ct);
```

- Implementations belong in `Infrastructure/Repositories/`.

## Business Method Naming

Use intention-revealing, domain-language names. Avoid CRUD verbs (`Create`, `Update`, `Delete`, `Get`, `Set`).

| Wrong | Correct |
|---|---|
| `UpdateStatus()` | `Submit()`, `Approve()`, `Reject()` |
| `AddItem()` | `AttachItem()` or `RecordExpense()` |
| `DeleteReport()` | `DiscardReport()` |

## Domain Rules for expense-report

- `ExpenseItem` is an entity owned by `ExpenseReport`; never persisted or queried independently.
- `TotalAmount` is a derived value — recalculate inside the aggregate whenever items change.
- Status transitions are guarded inside the aggregate; throw `BusinessException` on invalid transitions.
- Only `DRAFT` reports may have items added, updated, or removed.
- `APPROVED` is a terminal state; no further transitions are allowed.
