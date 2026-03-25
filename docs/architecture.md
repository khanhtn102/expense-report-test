# Architecture Document — Expense Report API

## 1. Overview

The Expense Report API is a **modular monolith** built on **ASP.NET Core 8**. It is a single deployable binary composed of isolated domain modules, each owning its own database schema, persistence layer, CQRS handlers, and HTTP endpoints. The design intentionally mirrors what a production system would look like before a microservices split is warranted.

---

## 2. Technology Stack

### Runtime & Framework

| Technology | Version | Role |
|---|---|---|
| **ASP.NET Core** | 8.0 | Web host, middleware pipeline, dependency injection |
| **.NET SDK** | 8.0 | Target framework for all projects |
| **C#** | 12 | Language; file-scoped namespaces, primary constructors, collection expressions |

### API Layer

| Technology | Version | Role |
|---|---|---|
| **Carter** | 8.0.0 | Minimal API endpoint registration via `ICarterModule` — replaces MVC controllers |
| **Swashbuckle / Swagger** | 6.4.0 | OpenAPI spec generation and Swagger UI at `/swagger` |

Carter groups endpoints by module. Each module registers its own `ICarterModule` classes. `Program.cs` calls `AddCarterWithAssemblies(...)` once, passing all module assemblies.

### CQRS & Messaging

| Technology | Version | Role |
|---|---|---|
| **MediatR** | 12.4.1 | In-process CQRS dispatcher — all commands and queries go through `ISender.Send(...)` |
| **FluentValidation** | 11.11.0 | Command validation; runs inside `ValidationBehavior<TRequest, TResponse>` before every handler |
| **MassTransit** | 8.3.6 | Message bus abstraction over Azure Service Bus |
| **MassTransit.Azure.ServiceBus.Core** | 8.3.6 | Transport adapter — publishes domain events to Azure Service Bus topics |

CQRS contracts (`ICommand<T>`, `IQuery<T>`, `ICommandHandler<T>`, `IQueryHandler<T>`) live in `Expense.Shared.Contracts` which depends only on MediatR, keeping it lightweight.

### Persistence

| Technology | Version | Role |
|---|---|---|
| **Entity Framework Core** | 8.0.8 | ORM — code-first, per-module `DbContext`, SQL Server provider |
| **Microsoft.EntityFrameworkCore.SqlServer** | 8.0.8 | SQL Server / Azure SQL transport |
| **Microsoft.EntityFrameworkCore.Design** | 8.0.8 | Design-time tools for `dotnet ef migrations` |

Each module defines an `internal` `DbContext` with its own schema (e.g., `authorization`, `expense_report`), migrations folder, and `IDesignTimeDbContextFactory`. Migrations are applied automatically on startup via `UseMigration<TContext>()`.

### Object Mapping

| Technology | Version | Role |
|---|---|---|
| **AutoMapper** | 13.0.1 | Maps domain models to DTOs inside handlers via `ApplicationAggregateArgument<TContext>.Mapper` |

### Authentication & Session

| Technology | Version | Role |
|---|---|---|
| **Auth0** (external SaaS) | — | Identity provider — issues JWTs via OAuth 2.0 authorization code flow |
| **Microsoft.AspNetCore.Authentication.JwtBearer** | 8.0.8 | Validates Auth0-issued JWTs on every request |
| **Microsoft.IdentityModel.Protocols.OpenIdConnect** | 8.14.0 | Lazy OpenID Connect metadata retrieval from Auth0's `.well-known` endpoint |
| **IMemoryCache** (built-in) | — | Session store — maps `SessionId → value` in-process (see ADR-004 for scale-out limitation) |

Authentication flow: client exchanges an Auth0 authorization code → API calls Auth0 token endpoint → stores `SessionId` in `IMemoryCache` → returns tokens + `SessionId` to client. All subsequent requests must carry `Authorization: Bearer <token>` **and** `X-Session-Id: <id>`.

### Authorization

Scope-based RBAC is enforced via a custom `ScopeAuthorizationHandler` (implements `IAuthorizationHandler`). Scopes are resolved from the `authorization` DB schema:

```
User → UserRole → Role → RoleFunction → Function.Scope
```

Resolved scopes are cached in `IMemoryCache` (30-minute sliding window) to avoid a DB round-trip on every request. Named policies (one per scope string) are registered at startup by `ScopePolicyRegistration`. Each Carter endpoint declares its required scope via `.RequireAuthorization("<scope>")`.

### Background Jobs

| Technology | Version | Role |
|---|---|---|
| **Quartz.NET** | 3.13.1 | Job scheduler — runs the outbox processor every 10 seconds |
| **Quartz.Extensions.Hosting** | 3.13.1 | Integrates Quartz with `IHostedService` lifecycle |

### Outbox Pattern

Domain events raised by aggregate roots are captured by `OutboxMessagesInterceptor` (a `SaveChangesInterceptor`) at the point of `SaveChangesAsync`. Events are serialized to JSON and written to the `OutboxMessage` table in the same transaction as the business data. `ProcessOutboxMessageJob<TContext>` (Quartz) picks them up every 10 seconds and publishes via MassTransit.

This decouples transactional writes from messaging — if the service bus is temporarily unavailable, events are not lost.

> **Known limitation**: see ADR-004. The current outbox processor has no distributed lock. Running multiple instances can cause duplicate event publishing. Redis + RedLock.net is the intended fix.

### Serialization

| Technology | Version | Role |
|---|---|---|
| **System.Text.Json** (built-in) | — | HTTP request/response serialization (ASP.NET Core default) |
| **Newtonsoft.Json** | 13.0.3 | Outbox message event serialization (`GetJson()` extension) |

### Testing

| Technology | Version | Role |
|---|---|---|
| **xUnit** | 2.9.3 | Test framework for all test projects |
| **NetArchTest.Rules** | — | Architecture enforcement — asserts forbidden layer dependencies at build time |
| **Microsoft.AspNetCore.Mvc.Testing** | 8.0.8 | `WebApplicationFactory<Program>` for full HTTP integration tests |
| **Microsoft.EntityFrameworkCore.Sqlite** | 8.0.8 | In-process SQLite database for integration tests — no Docker required |
| **Microsoft.Data.Sqlite** | 8.0.8 | SQLite ADO.NET driver |

---

## 3. Solution Structure

```
expense-report/
├── Expense.Api/                        # Host: bootstraps modules, no business logic
│   ├── Program.cs                      # DI registration, middleware pipeline
│   ├── AuthenticationRegistration.cs   # JwtBearer lazy setup
│   └── Authorization/
│       ├── ScopeAuthorizationHandler.cs
│       └── ScopePolicyRegistration.cs
│
├── Expense.Shared/                     # Cross-cutting infrastructure
│   ├── Data/
│   │   ├── ApplicationAggregateArgument.cs   # DbContext + IMapper bundle for handlers
│   │   ├── Interceptors/
│   │   │   ├── AuditableEntityInterceptor.cs # Sets CreatedAt / UpdatedAt
│   │   │   └── OutboxMessagesInterceptor.cs  # Captures domain events → OutboxMessage
│   │   ├── Outbox/
│   │   │   ├── OutboxMessage.cs
│   │   │   ├── OutboxMessageBuilder.cs
│   │   │   └── ProcessOutboxMessageJob.cs    # Quartz job
│   │   └── Migration.cs                      # UseMigration<TContext>() extension
│   ├── Behaviors/
│   │   └── ValidationBehavior.cs             # MediatR pipeline: FluentValidation
│   ├── Domain/                               # Entity<T>, BaseEntity<T>, AuditEntity<T>, Aggregate<T>
│   ├── Exceptions/                           # BusinessException, NotFoundException, RepositoryException
│   ├── Middleware/
│   │   └── ExceptionHandlerMiddleware.cs     # Global: BusinessException→400, NotFoundException→404
│   └── Configuration/                        # MediatR, Carter registration helpers
│
├── Expense.Shared.Contracts/           # CQRS interfaces only — depends solely on MediatR
│   └── CQRS/                           # ICommand<T>, IQuery<T>, ICommandHandler<T>, IQueryHandler<T>
│
├── Expense.Shared.Messaging/           # MassTransit + Azure Service Bus wiring
│   └── MassTransitRegistration.cs
│
└── Modules/
    ├── Authorization/Authorization/
    │   ├── APIs/                        # Carter: AuthenticationEndpoints, UserEndpoints
    │   ├── APIs/Middleware/             # SessionValidationMiddleware
    │   ├── Command/                     # SignIn, Logout, RefreshToken, CreateUser, UpdateUser
    │   ├── Query/                       # GetUserById, GetIdentityConfiguration, GetUserScopes
    │   ├── Domain/Models/               # User, Role, Function, UserRole, RoleFunction
    │   ├── Domain/Repositories/         # IAuthenticationRepository
    │   ├── Infrastructure/              # AuthorizationContext, model builders, seeder
    │   └── AuthorizationModule.cs       # AddAuthorizationModule() / UseAuthorizationModule()
    │
    └── ExpenseReport/ExpenseReport/
        ├── APIs/                        # Carter: ExpenseReportEndpoints, ExpenseItemEndpoints, AdminExpenseReportEndpoints
        ├── Command/                     # Create, Update, Delete, Submit, Approve, Reject, ResetToDraft, AddItem, UpdateItem, RemoveItem
        ├── Query/                       # GetById, ListByUser, ListAll
        ├── Domain/Models/               # ExpenseReport (aggregate), ExpenseItem (entity), ReportStatus (enum)
        ├── Domain/Dtos/                 # Request/response DTOs, AutoMapper profile
        ├── Domain/Repositories/         # IExpenseReportRepository
        ├── Infrastructure/              # ExpenseReportContext, model builders, repository impl
        └── ExpenseReportModule.cs       # AddExpenseReportModule() / UseExpenseReportModule()
```

---

## 4. Request Lifecycle

```
┌─────────────┐
│  HTTP Client │
└──────┬──────┘
       │  POST /api/expense-reports/{id}/submit
       ▼
┌─────────────────────────────────────────────────────────┐
│  ASP.NET Core Middleware Pipeline                        │
│                                                         │
│  1. ExceptionHandlerMiddleware  ◄── catches all throws  │
│  2. UseAuthentication           ◄── validates JWT       │
│  3. SessionValidationMiddleware ◄── validates SessionId │
│  4. UseAuthorization            ◄── checks scope policy │
└─────────────────────────┬───────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────┐
│  Carter Endpoint                     │
│  ExpenseReportEndpoints              │
│  .RequireAuthorization               │
│    ("expense-reports:submit")        │
│                                     │
│  Extracts userId from JWT claims    │
│  Builds SubmitExpenseReportCommand  │
│  await sender.Send(command)         │
└─────────────────┬───────────────────┘
                  │
                  ▼
┌─────────────────────────────────────┐
│  MediatR Pipeline                    │
│                                     │
│  ValidationBehavior                 │
│  └─ FluentValidation validators     │
│                                     │
│  SubmitExpenseReportCommandHandler  │
│  └─ IExpenseReportRepository        │
│     └─ FindReportByIdAndUserAsync   │
│     └─ report.Submit()              │  ◄── state machine on aggregate
│     └─ SaveReportAsync             │
└─────────────────┬───────────────────┘
                  │
                  ▼
┌─────────────────────────────────────────────────────┐
│  EF Core SaveChangesAsync                            │
│                                                     │
│  AuditableEntityInterceptor  ── sets UpdatedAt      │
│  OutboxMessagesInterceptor   ── serializes events   │
│                                 to OutboxMessage    │
│                                 in same transaction │
└─────────────────────────────────────────────────────┘
                  │ (every 10 seconds, async)
                  ▼
┌─────────────────────────────────────┐
│  ProcessOutboxMessageJob (Quartz)   │
│  └─ reads OutboxMessage rows        │
│  └─ ISendEndpointProvider.Send(...) │
│  └─ marks rows processed           │
└─────────────────┬───────────────────┘
                  │
                  ▼
        Azure Service Bus
```

---

## 5. Database Schema

Each module owns an isolated SQL schema. There are no cross-schema foreign keys.

```
┌─────────────────────────────────────────────────────────┐
│  Schema: authorization                                   │
│                                                         │
│  Users ──── UserRoles ──── Roles                        │
│                               └── RoleFunctions ──── Functions
│  OutboxMessage                                          │
└─────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────┐
│  Schema: expense_report                                  │
│                                                         │
│  ExpenseReports ──── ExpenseItems (CASCADE DELETE)      │
│  OutboxMessage                                          │
└─────────────────────────────────────────────────────────┘
```

`UserId` on `ExpenseReports` is a reference by value (GUID) — no FK to the `authorization` schema. Module isolation is enforced by convention, not by database constraints.

---

## 6. Authentication & Authorization Flow

```
Client                   API                       Auth0
  │                       │                          │
  │── POST /auth/signin ──►│                          │
  │   { Code }            │── POST /oauth/token ────►│
  │                       │◄─ { access_token,        │
  │                       │     id_token,            │
  │                       │     refresh_token }      │
  │                       │                          │
  │                       │  store SessionId         │
  │                       │  in IMemoryCache         │
  │◄── { tokens,          │                          │
  │      SessionId } ─────│                          │
  │                       │                          │
  │── GET /api/expense-reports ──────────────────────│
  │   Authorization: Bearer <token>                  │
  │   X-Session-Id: <id>                             │
  │                       │                          │
  │                       │  JwtBearerMiddleware      │
  │                       │  validates token against  │
  │                       │  Auth0 signing keys       │
  │                       │                          │
  │                       │  SessionValidationMiddleware
  │                       │  checks IMemoryCache     │
  │                       │                          │
  │                       │  ScopeAuthorizationHandler
  │                       │  resolves user scopes    │
  │                       │  from DB (cached 30 min) │
  │                       │                          │
  │◄── 200 OK ────────────│                          │
```

---

## 7. Module Registration Pattern

Every module follows the same self-registration convention. `Program.cs` never contains module-specific business logic — only wiring calls:

```csharp
// 1. Declare module assemblies
var authenAssembly      = typeof(AuthorizationModule).Assembly;
var expenseReportAssembly = typeof(ExpenseReportModule).Assembly;

// 2. Register shared infrastructure (Carter, MediatR, MassTransit)
builder.Services.AddCarterWithAssemblies(authenAssembly, expenseReportAssembly);
builder.Services.AddMediatRWithAssemblies(authenAssembly, expenseReportAssembly);
builder.Services.AddMassTransitWithAssemblies(builder.Configuration, authenAssembly, expenseReportAssembly);

// 3. Register module services
builder.Services.AddAuthorizationModule(builder.Configuration);
builder.Services.AddExpenseReportModule(builder.Configuration);

// 4. Middleware (order is required)
app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();
app.UseAuthorization();

// 5. Apply EF migrations and run seeders
app.UseAuthorizationModule();
app.UseExpenseReportModule();
```

Adding a new module requires: one assembly reference, one `Add<Name>Module()` call, one `Use<Name>Module()` call.

---

## 8. Test Architecture

```
Tests/
├── UnitTests/
│   ├── Expense.Domain.Tests/       # Aggregate state machine, item operations, TotalAmount
│   ├── Expense.Command.Tests/      # Command handler orchestration (placeholder — no tests yet)
│   └── Expense.Query.Tests/        # Query handler logic (placeholder — no tests yet)
│
└── IntegrationTests/
    ├── Expense.Api.Tests/          # Full HTTP pipeline via WebApplicationFactory
    │   ├── Infrastructure/
    │   │   ├── ExpenseApiFactory.cs              # Replaces SQL Server → SQLite, Auth0 → TestAuthHandler
    │   │   ├── TestAuthHandler.cs                # Always authenticates with a fixed test identity
    │   │   └── PermissiveScopeAuthorizationHandler.cs  # Bypasses DB scope lookup
    │   └── ExpenseReport/
    │       └── HappyPathTests.cs   # DRAFT → SUBMITTED → APPROVED end-to-end
    │
    ├── Expense.Infrastructure.Tests/  # Repository tests against real DB (placeholder)
    └── Expense.Architecture.Tests/   # NetArchTest — forbidden layer dependency rules
```

Integration tests require **no external dependencies** — SQLite runs in a temp file, Auth0 is replaced by a fake scheme, and the MassTransit hosted service is removed from the test host.
