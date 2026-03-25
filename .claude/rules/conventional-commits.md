---
description: Conventional Commits specification for all git commit messages
---

# Conventional Commits

All commit messages must follow the [Conventional Commits](https://www.conventionalcommits.org/) specification.

## Format

```
<type>[optional scope]: <description>
```

- First line must not exceed **72 characters**.
- Description: short, imperative mood, no capital first letter, no period at the end.
- Use English for all commit messages.
- One commit = one logical change.

## Types

| Type | When to use |
|---|---|
| `feat` | New feature or endpoint |
| `fix` | Bug fix |
| `refactor` | Code change that neither fixes a bug nor adds a feature |
| `docs` | Documentation only |
| `style` | Formatting, whitespace (no logic change) |
| `test` | Adding or updating tests |
| `build` | Build system, `.csproj`, NuGet changes |
| `ci` | CI/CD pipeline changes |
| `chore` | Maintenance tasks (migrations, config updates) |
| `revert` | Revert a previous commit |
| `perf` | Performance improvement |

## Scopes for expense-report

Use the scope to identify the affected module or layer:

- `auth` — Authorization module
- `expense-report` — ExpenseReport module
- `expense-item` — ExpenseItem operations
- `domain` — Domain model changes
- `infra` — Infrastructure / EF Core / migrations
- `api` — Carter endpoints
- `shared` — Expense.Shared or Expense.Shared.Contracts

## Examples

```
feat(expense-report): add submit report endpoint
fix(domain): correct status transition guard for rejected reports
refactor(infra): extract total_amount recalculation into aggregate
chore(expense-report): add EF Core migration for ExpenseItem table
feat(auth): add admin role policy to approve endpoint
```

## Breaking Changes

Add `!` after the type/scope and detail the break in the commit body:

```
feat(api)!: change report list response shape to paginated wrapper

BREAKING CHANGE: clients must handle the new { items, total } envelope.
```
