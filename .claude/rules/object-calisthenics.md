---
description: Object Calisthenics — 9 rules for clean, maintainable C# code
paths:
  - "expense-report/**/*.cs"
---

# Object Calisthenics

> These are the 9 original Object Calisthenics rules. Do not add, replace, or remove any of them.

## 1. One Level of Indentation per Method

Extract helper methods to avoid nesting. Use LINQ filtering before loops.

```csharp
// Wrong
public void NotifyOwners() {
    foreach (var report in reports) {
        if (report.IsSubmitted) {
            notifier.Send(report.OwnerId);
        }
    }
}

// Correct
public void NotifyOwners() {
    foreach (var report in reports.Where(r => r.IsSubmitted))
        notifier.Send(report.OwnerId);
}
```

## 2. Don't Use the ELSE Keyword

Use early returns, guard clauses, and the fail-fast principle instead.

```csharp
// Wrong
public void Submit(ExpenseReport report) {
    if (report.Status == ReportStatus.Draft) {
        report.Submit();
    } else {
        throw new BusinessException("Only DRAFT reports can be submitted.");
    }
}

// Correct
public void Submit(ExpenseReport report) {
    if (report.Status != ReportStatus.Draft)
        throw new BusinessException("Only DRAFT reports can be submitted.");
    report.Submit();
}
```

## 3. Wrap All Primitives and Strings

Wrap primitive domain concepts in value objects to add validation and meaning.

```csharp
// Wrong
public class ExpenseItem { public decimal Amount { get; set; } }

// Correct
public sealed record Money(decimal Amount, string Currency)
{
    public Money { if (Amount < 0) throw new ArgumentOutOfRangeException(nameof(Amount)); }
}
public class ExpenseItem { public Money Cost { get; private set; } }
```

## 4. First Class Collections

A class that wraps a collection must contain no other instance fields.

```csharp
// Wrong
public class ExpenseReport {
    public List<ExpenseItem> Items { get; private set; }
    public decimal ComputeTotal() => Items.Sum(i => i.Amount);
}

// Correct
public sealed class ExpenseItemCollection {
    private readonly List<ExpenseItem> _items = [];
    public void Add(ExpenseItem item) => _items.Add(item);
    public decimal ComputeTotal() => _items.Sum(i => i.Cost.Amount);
    public IReadOnlyList<ExpenseItem> All => _items.AsReadOnly();
}
```

## 5. One Dot per Line

Avoid chaining multiple method calls on a single line.

```csharp
// Wrong
var total = report.Items.Where(i => i.IsValid).Sum(i => i.Amount).ToString("C");

// Correct
var validItems = report.Items.Where(i => i.IsValid);
var total = validItems.Sum(i => i.Amount);
var formatted = total.ToString("C");
```

## 6. Don't Abbreviate

Use full, descriptive names for all identifiers.

```csharp
// Wrong
var rpt = await repo.FindAsync(id);
var amt = rpt.TotalAmount;

// Correct
var report = await _expenseReportRepository.FindReportByIdAsync(id, ct);
var totalAmount = report.TotalAmount;
```

## 7. Keep Entities Small

- Maximum **10 methods** per class.
- Maximum **50 lines** per class.
- Maximum **10 classes** per namespace.

Split responsibilities into separate classes when limits are approached.

## 8. No More Than Two Instance Variables

Limit classes to two instance variables (excluding loggers).

```csharp
// Wrong
public class CreateReportHandler {
    private readonly IExpenseReportRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<CreateReportHandler> _logger;
}

// Correct — consolidate cross-cutting concerns
public class CreateReportHandler {
    private readonly IExpenseReportRepository _repository;
    private readonly INotificationService _notificationService;
    private readonly ILogger<CreateReportHandler> _logger; // not counted
}
```

## 9. No Getters/Setters in Domain Classes

Domain aggregates and entities must not expose public setters. Use private constructors and factory methods.

```csharp
// Wrong
public class ExpenseReport {
    public ReportStatus Status { get; set; }
}

// Correct
public sealed class ExpenseReport {
    public ReportStatus Status { get; private set; }
    private ExpenseReport() { }
    public static ExpenseReport Create(...) => new ExpenseReport { ... };
    public void Submit() { /* mutate Status here */ }
}
```
