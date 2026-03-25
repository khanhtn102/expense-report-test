---
description: Clean Architecture principles for the expense-report modular monolith
paths:
  - "expense-report/**/*.cs"
---

# Clean Architecture

## Solution Structure

The expense-report solution is a **modular monolith** — each domain module is a self-contained C# project inside `expense-report/Modules/`. Shared infrastructure lives in dedicated shared projects.

```
expense-report/
├── Expense.Api/                        # Host: bootstraps all modules, Carter routing, middleware
├── Expense.Shared/                     # Cross-cutting: outbox, interceptors, behaviors, exceptions, ApplicationAggregateArgument
├── Expense.Shared.Contracts/           # CQRS interfaces: ICommand<T>, IQuery<T>, ICommandHandler<T>, IQueryHandler<T>
├── Expense.Shared.Messaging/           # MassTransit consumers/event base types
└── Modules/
    └── <Name>/
        └── <Name>/
            ├── <Name>Module.cs         # Add<Name>Module() / Use<Name>Module() extension methods
            ├── APIs/                   # Carter endpoints (ICarterModule)
            ├── Command/Commands/       # ICommand<T> records
            ├── Command/CommandHandlers/# ICommandHandler<T> implementations
            ├── Query/Queries/          # IQuery<T> records
            ├── Query/QueryHandlers/    # IQueryHandler<T> implementations
            ├── Domain/Models/          # Aggregate roots (factory method pattern)
            ├── Domain/Dtos/            # Request/response DTOs + AutoMapper profiles
            ├── Domain/Repositories/    # Repository interfaces
            ├── Infrastructure/         # DbContext, EF model builders, repository implementations
            └── Migrations/
```

## Layer Dependency Rules

- **Domain** (`Domain/Models/`, `Domain/Repositories/`): no dependencies on other layers. Pure business logic only.
- **Application** (`Command/`, `Query/`): depends on Domain and `Expense.Shared.Contracts`. No direct EF Core or infrastructure references.
- **Infrastructure** (`Infrastructure/`): depends on Domain. Implements repository interfaces. Owns the `DbContext`.
- **API** (`APIs/`): depends on Application (dispatches via MediatR) and Domain (DTOs). Does not call repositories directly.
- **Shared** (`Expense.Shared`, `Expense.Shared.Contracts`): no dependency on any module.

## Key Patterns

- Handlers receive `ApplicationAggregateArgument<TContext>` (bundles `DbContext` + `IMapper`) — never inject `DbContext` or `IMapper` individually into handlers.
- Use `BusinessException` for domain rule violations, `NotFoundException` for missing entities, `RepositoryException` for persistence failures.
- All modules self-register via extension methods — `Program.cs` only calls `Add<Name>Module()` / `Use<Name>Module()`.
- Carter handles routing; MediatR handles dispatch; no controllers.

## Testing & Architecture Validation

> Test projects do not exist yet — they will be added. This section defines the target structure to follow when they are created.

### Project Structure

```text
expense-report/
└── Tests/
    ├── UnitTests/
    │   ├── Expense.Domain.Tests/          # Aggregate logic, state machine, value objects
    │   ├── Expense.Command.Tests/         # Command handler logic (Moq repositories)
    │   └── Expense.Query.Tests/           # Query handler logic (Moq repositories)
    └── IntegrationTests/
        ├── Expense.Infrastructure.Tests/  # EF Core repositories (Testcontainers SQL Server)
        ├── Expense.Api.Tests/             # Full HTTP flow (WebApplicationFactory)
        └── Expense.Architecture.Tests/    # Layer dependency enforcement (NetArchTest)
```

### Layer Coverage

| Test project | What it covers | Tools |
| --- | --- | --- |
| `Expense.Domain.Tests` | Aggregate invariants, state machine transitions | xUnit |
| `Expense.Command.Tests` | Command handler orchestration, validation | xUnit, Moq |
| `Expense.Query.Tests` | Query handler logic | xUnit, Moq |
| `Expense.Infrastructure.Tests` | EF Core repositories against real SQL Server | xUnit, Testcontainers |
| `Expense.Api.Tests` | HTTP endpoints, auth, full pipeline | xUnit, WebApplicationFactory |
| `Expense.Architecture.Tests` | Forbidden layer dependencies (NetArchTest) | xUnit, NetArchTest |

### Architecture Test Rules (NetArchTest)

Enforce these dependency rules in `Expense.Architecture.Tests/ArchitectureTests.cs`:

- **Domain** must have no dependency on Application, Infrastructure, or EF Core.
- **Application** (`Command/`, `Query/`) must not reference EF Core or Infrastructure directly.
- **Infrastructure** must not reference the API layer.
- **API** must not reference Infrastructure repositories directly (only via MediatR dispatch).

```csharp
// Example skeleton — adapt namespaces to match Expense.* assemblies
[Fact]
public void Domain_ShouldNotDependOn_Infrastructure()
{
    var result = Types.InAssembly(DomainAssembly)
        .Should().NotHaveDependencyOn("Microsoft.EntityFrameworkCore")
        .GetResult();

    Assert.True(result.IsSuccessful);
}
```

## Coding Conventions

- File-scoped namespaces; one type per file.
- Follow Microsoft .NET C# coding conventions.
- Use dependency injection for all cross-layer dependencies; no service locator.
- Avoid circular dependencies between modules — modules must not reference each other directly.
