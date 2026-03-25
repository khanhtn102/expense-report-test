# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build
dotnet build

# Run the API
dotnet run --project expense-report/Expense.Api

# Hot reload
dotnet watch --project expense-report/Expense.Api

# Add EF Core migration (run from expense-report/ directory)
dotnet ef migrations add <MigrationName> \
  --project Modules/<Name>/<Name> \
  --startup-project Expense.Api \
  --context <Name>Context

# Apply migrations
dotnet ef database update \
  --project Modules/<Name>/<Name> \
  --startup-project Expense.Api \
  --context <Name>Context
```

**Example for the Authorization module:**

```bash
dotnet ef migrations add Init \
  --project Modules/Authorization/Authorization \
  --startup-project Expense.Api \
  --context AuthorizationContext
```

There are no test projects in this codebase.

## Solution Layout

```text
expense-report/
├── Expense.Api/                    # Host: bootstraps all modules, no business logic
├── Expense.Shared/                 # Cross-cutting: entity hierarchy, interceptors, outbox, behaviors, exceptions
├── Expense.Shared.Contracts/       # CQRS interfaces only (depends solely on MediatR)
├── Expense.Shared.Messaging/       # MassTransit + Azure Service Bus registration
└── Modules/
    └── Authorization/Authorization/ # Auth0 sign-in, session management, user/role CRUD
```

Each module is a self-contained classlib project — its own `DbContext`, EF schema, migrations, domain models, handlers, and Carter endpoints.

## Architecture

### CQRS Handler Injection Rule

Handlers receive `ApplicationAggregateArgument<TContext>` which bundles `DbContext` + `IMapper`:

```csharp
internal class CreateUserCommandHandler(ApplicationAggregateArgument<AuthorizationContext> aggregateArgument)
    : ICommandHandler<CreateUserCommand> { ... }
```

**Exception:** When a handler needs additional dependencies (e.g., `IMemoryCache`, `IOptions<T>`, a repository), inject them directly alongside `ApplicationAggregateArgument<T>` — see `SingInCommandHandler` for reference.

### Domain Entity Hierarchy

```text
Entity<T>
  └─ BaseEntity<T>      — CreatedAt, CreatedBy
       └─ AuditEntity<T> — UpdatedAt, UpdatedBy, IsDeleted
            └─ Aggregate<T> — owns List<IDomainEvent>, used as aggregate root base
```

Aggregate roots must use a `static Create(...)` factory method and a private constructor. Use `Utils.GetNewGuid()` for new `Guid` IDs.

### Module DbContext

Each module defines an `internal` `DbContext` with its own SQL schema:

```csharp
internal class AuthorizationContext : DbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("authorization"); // schema = module name
        // ...
    }
}
```

Migration history table also uses the module schema: `o.MigrationsHistoryTable(HistoryRepository.DefaultTableName, schema: "authorization")`.

### Outbox Event Pipeline

1. `OutboxMessagesInterceptor` — on `SaveChangesAsync`, extracts domain events from all tracked aggregates, serializes them to `OutboxMessage` rows, clears events from aggregates.
2. `ProcessOutboxMessageJob<TContext>` — Quartz job, runs every 10 seconds, reads unprocessed `OutboxMessage` rows, publishes to MassTransit, marks as processed.
3. MassTransit forwards to Azure Service Bus (retry: 3 × 5 seconds).

`OutboxMessages` must be in every module's `DbContext` and configured with `modelBuilder.BuildOutboxMessage()`.

### Validation

`ValidationBehavior<TRequest, TResponse>` is a MediatR pipeline behavior that runs `FluentValidation` validators for all `ICommand<T>` requests before the handler executes. Validators live alongside their command in `Command/Commands/`.

### Authentication Flow

1. Client `POST /api/auth/signin` with `{ Code }` (Auth0 authorization code).
2. `SingInCommandHandler` calls `IAuthenticationRepository.ExchangeTokenAsync(code)` → Auth0 returns tokens.
3. A `sessionId = Guid.NewGuid()` is stored in `IMemoryCache` with key `CacheKey.SessionPrefix + sessionId` (sliding expiration, default 30 min from `Session:TimeoutMinutes`).
4. Response returns `AuthenticationDto` (tokens + `SessionId`).
5. All authenticated requests require `Authorization: Bearer <token>` **and** `X-Session-Id: <id>`.
6. `SessionValidationMiddleware` (between `UseAuthentication` and `UseAuthorization`) validates the session. `IMemoryCache.TryGetValue()` automatically extends the sliding expiration on each valid request.

**Excluded paths** (no session check): `/api/auth/signin`, `/api/auth/identity-configuration`, `/api/auth/refresh-token`, `/swagger`, `/health`.

### Program.cs Registration Order

```csharp
// 1. Declare module assembly
var authenAssembly = typeof(AuthorizationModule).Assembly;

// 2. Register shared infrastructure
builder.Services.AddCarterWithAssemblies(authenAssembly);
builder.Services.AddMediatRWithAssemblies(authenAssembly);       // also registers ValidationBehavior
builder.Services.AddMassTransitWithAssemblies(builder.Configuration, authenAssembly);

// 3. Register module services
builder.Services.AddAuthorizationModule(builder.Configuration);

// 4. Middleware (order is required)
app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();
app.UseAuthorization();

// 5. Use module (applies EF migrations on startup)
app.UseAuthorizationModule();
```

When adding a new module: add its assembly to the three `With Assemblies` calls, call `Add<Name>Module()` / `Use<Name>Module()`, and add a `ProjectReference` in both `Expense.Api.csproj` and the module's `.csproj` (referencing `Expense.Shared`).

### InfrastructureRegistration Pattern

Every module's `InfrastructureRegistration.cs` must register in this order:

```csharp
services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
services.AddScoped<ISaveChangesInterceptor, OutboxMessagesInterceptor>();
services.AddDbContext<TContext>((sp, options) => {
    options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
    options.UseSqlServer(configuration["Database:ConnectionString"],
        o => o.MigrationsHistoryTable(HistoryRepository.DefaultTableName, schema: "<modulename>"));
});
services.AddTransient<ApplicationAggregateArgument<TContext>>();
services.AddOutboxMessagesProcessor<TContext>();
```

### Visibility Conventions

- Module `DbContext`: `internal`
- Domain models, handlers, repositories: `internal`
- Module registration class (`<Name>Module.cs`), Carter endpoint classes, CQRS command/query records, DTOs, repository interfaces: `public`

## Reference Documents

Detailed documentation lives in `docs/`. Read these before making changes to the areas they cover:

| Document | Covers |
| --- | --- |
| [`docs/architecture.md`](docs/architecture.md) | Full technology stack, solution structure, request lifecycle, database schema, module registration pattern, test architecture |
| [`docs/sso-authentication-code-flow.md`](docs/sso-authentication-code-flow.md) | OAuth 2.0 Authorization Code Flow with Auth0 — sign-in, token exchange, session creation, JWT validation, `SessionValidationMiddleware`, token refresh, logout |
| [`docs/authorization-entity-relationship.md`](docs/authorization-entity-relationship.md) | Authorization module entity relationships — User, Role, Function, UserRole, RoleFunction, scope resolution chain |

## Configuration

Required `appsettings.json` sections:

| Key | Purpose |
| --- | --- |
| `Database:ConnectionString` | SQL Server (localdb default: `expense-report` catalog) |
| `Identity:ClientId/ClientSecret` | Auth0 app credentials |
| `Identity:MetadataUri/AuthorizeUri/TokenUri/RedirectUri` | Auth0 endpoints |
| `Session:TimeoutMinutes` | Sliding session expiration (default: 30) |
| `AzureServiceBus:ConnectionString` | MassTransit transport |
