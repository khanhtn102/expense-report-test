---
description: Unit and integration test conventions for the expense-report project
paths:
  - "expense-report/Tests/**/*.cs"
---

# Testing Rules

## Libraries and Tools

| Concern | Library |
|---|---|
| Test framework | `xunit` |
| Mocks | `Moq` |
| Integration / DB | `Testcontainers` (SQL Server container) |

> Microcks is not used — there are no SOAP or external service contracts in this project.

## Project Structure

```
expense-report/
└── Tests/
    ├── UnitTests/
    │   ├── Expense.Domain.Tests/          # Aggregate logic, state machine, value objects
    │   ├── Expense.Command.Tests/         # Command handler logic (Moq repositories)
    │   └── Expense.Query.Tests/           # Query handler logic (Moq repositories)
    └── IntegrationTests/
        ├── Expense.Infrastructure.Tests/  # EF Core repositories against real SQL Server (Testcontainers)
        └── Expense.Api.Tests/             # Full HTTP flow via WebApplicationFactory
```

## Unit Tests (`Tests/UnitTests/`)

- Cover the **Domain** (`Domain/Models/`), **Command handlers**, and **Query handlers** layers only.
- Use `Moq` to mock all repository and service dependencies.
- Do not touch real databases or external services.
- Focus on: aggregate state machine transitions, invariant violations, handler orchestration, validation.

```csharp
// Naming: MethodName_Scenario_ExpectedOutcome
[Fact]
public void Submit_WhenStatusIsDraft_TransitionsToSubmitted() { }

[Fact]
public void Submit_WhenStatusIsNotDraft_ThrowsBusinessException() { }
```

## Integration Tests (`Tests/IntegrationTests/`)

- Cover **Infrastructure repositories** and **API endpoints** end-to-end.
- Use `Testcontainers` to spin up a real SQL Server container for repository tests.
- Use `WebApplicationFactory<Program>` for API-level HTTP tests.
- Validate the full business flow including EF persistence, status transitions, and RBAC.

## Best Practices

- Write tests before implementation (TDD).
- Use explicit, intention-revealing test names — `MethodName_Scenario_ExpectedOutcome`.
- One assertion per test where possible; assert behaviour, not internal state.
- Run `dotnet test` after every significant change.

## Priority Coverage for expense-report

These scenarios must have unit test coverage:

| Scenario | Layer |
|---|---|
| `DRAFT → SUBMITTED` valid transition | Domain |
| `SUBMITTED → APPROVED` valid transition | Domain |
| `SUBMITTED → REJECTED` valid transition | Domain |
| Any invalid transition throws `BusinessException` | Domain |
| `APPROVED` is terminal — no further transitions | Domain |
| Item add/edit/delete blocked when status ≠ `DRAFT` | Domain |
| `TotalAmount` recalculates correctly when items change | Domain |
| Admin cannot approve/reject their own reports (if rule applies) | Command |
| User cannot access another user's reports | Command/Query |
