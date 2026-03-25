---
description: C# coding style and formatting conventions for the expense-report project
paths:
  - "expense-report/**/*.cs"
---

# C# Coding Style

Follow the official [Microsoft .NET C# coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions). Prefer clarity and readability over brevity.

## Naming

- `PascalCase` — classes, methods, properties, records.
- `camelCase` — local variables and method parameters.
- `_camelCase` — private instance fields.
- `ALL_CAPS` — constants.
- Prefix interfaces with `I` (e.g., `IExpenseReportRepository`).
- Use meaningful, descriptive names; no abbreviations.

## Formatting

- 4 spaces for indentation; no tabs.
- **File-scoped namespaces** — all files must use `namespace Expense.<Module>.<Layer>;` style, not block-scoped.
- Blank line between method definitions.
- One type per file.

```csharp
// Correct
namespace Expense.ExpenseReport.Command.Commands;

public sealed record CreateExpenseReportCommand(...) : ICommand<Guid>;
```

## Variables

- Use `var` when the type is obvious from the right-hand side.
- Use explicit types when it improves clarity.

## Classes

- Make classes `sealed` by default. Only open them for inheritance when there is an explicit reason.
- Use `record` types for DTOs, commands, and queries.

## Null Checks & Exceptions

- Use guard clauses at the start of methods (fail fast).
- Always use `nameof()` for parameter names in exceptions — never hardcode strings.

```csharp
// Correct
throw new ArgumentNullException(nameof(title));

// Wrong
throw new ArgumentNullException("title");
```

## Modern C# Features

- Use pattern matching, expression-bodied members, and object/collection initializers where they improve readability.
- Use `required` properties and primary constructors where appropriate (.NET 8+).

## Comments & Documentation

- XML doc comments (`///`) for public APIs and interfaces.
- Comments explain *why*, not *what*.
- Remove all commented-out code before committing.
