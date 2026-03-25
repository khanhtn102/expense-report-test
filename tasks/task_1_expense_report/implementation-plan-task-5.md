# Implementation Plan — Task 5: InfrastructureRegistration & Repository

## 1. Technical Task Overview

Implement `InfrastructureRegistration.cs` following the Authorization module pattern (interceptors → DbContext → `ApplicationAggregateArgument` → outbox processor → repositories), and implement `ExpenseReportRepository` which satisfies `IExpenseReportRepository` using EF Core with eager-loading of items.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Infrastructure/`, `Infrastructure/Repositories/`
- **Shared Infrastructure Touched**: `Expense.Shared.Data` (`ApplicationAggregateArgument<T>`, `AuditableEntityInterceptor`, `OutboxMessagesInterceptor`, `OutboxProcessorRegistration`)
- **EF Migrations Required**: No (migration already in Task 4)
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create InfrastructureRegistration

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Infrastructure/InfrastructureRegistration.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Infrastructure` (file-scoped)
  - `internal static class InfrastructureRegistration`
  - Public entry: `internal static IServiceCollection AddInfrastructures(this IServiceCollection services, IConfiguration configuration)`
    - Calls private `services.AddDataAccess(configuration)`
    - Calls `services.AddOutboxMessagesProcessor<ExpenseReportContext>()`
    - Calls private `services.AddRepositories()`
  - Private `AddDataAccess`:
    - `services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>()`
    - `services.AddScoped<ISaveChangesInterceptor, OutboxMessagesInterceptor>()`
    - `services.AddDbContext<ExpenseReportContext>((sp, options) => { options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>()); options.UseSqlServer(configuration["Database:ConnectionString"], o => o.MigrationsHistoryTable(HistoryRepository.DefaultTableName, schema: "expense_report")); })`
    - `services.AddTransient<ApplicationAggregateArgument<ExpenseReportContext>>()`
  - Private `AddRepositories`:
    - `services.AddScoped<IExpenseReportRepository, ExpenseReportRepository>()`

---

### Step 2: Create ExpenseReportRepository

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Infrastructure/Repositories/ExpenseReportRepository.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Infrastructure.Repositories` (file-scoped)
  - `internal sealed class ExpenseReportRepository(ExpenseReportContext context) : IExpenseReportRepository`
  - Method implementations (signatures only — no bodies):

    | Method | EF Core intent |
    |---|---|
    | `FindReportByIdAsync(Guid id, CancellationToken ct)` | `context.ExpenseReports.Include(r => r.Items).FirstOrDefaultAsync(r => r.Id == id, ct)` |
    | `FindReportByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct)` | Same as above with additional `.Where(r => r.UserId == userId)` predicate |
    | `ListReportsByUserAsync(Guid userId, ReportStatus? status, CancellationToken ct)` | Filter by `UserId`; if `status != null` also filter `Status`; `.ToListAsync(ct)` |
    | `ListAllReportsAsync(ReportStatus? status, CancellationToken ct)` | Optional `Status` filter; `.ToListAsync(ct)` |
    | `SaveReportAsync(ExpenseReport report, CancellationToken ct)` | Check `context.Entry(report).State` — `Added` if new, `Modified` if existing. Then `context.SaveChangesAsync(ct)` |
    | `DeleteReportAsync(ExpenseReport report, CancellationToken ct)` | `context.ExpenseReports.Remove(report); await context.SaveChangesAsync(ct)` |

  - Note: `SaveReportAsync` may simplify to `context.ExpenseReports.Update(report); await context.SaveChangesAsync(ct)` if EF tracking handles both insert and update correctly

---

### Step 3: Wire into module entry point

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/ExpenseReportModule.cs`
- **Action**: Modify
- **Design Specifications**:
  - In `AddExpenseReportModule`: add `services.AddInfrastructures(configuration)`
  - In `AddExpenseReportModule`: add `services.AddAutoMapper(typeof(AutoMapperExpenseReportProfile))` (profile will be created in Task 9 — leave as a TODO comment for now)
  - In `UseExpenseReportModule`: add `app.UseMigration<ExpenseReportContext>()`

---

## 4. Security & Edge Cases

- **DbContext lifetime**: `ExpenseReportContext` is registered as `Scoped` (default for `AddDbContext`) — matches `IExpenseReportRepository` which is also `Scoped`. No lifetime mismatch.
- **Interceptor duplication**: `AuditableEntityInterceptor` and `OutboxMessagesInterceptor` are registered as `Scoped` per module — each module has its own DI scope. This is by design (each module's DbContext gets its own interceptor instances).
- **Item eager-loading**: All `Find*` methods must `.Include(r => r.Items)` — aggregate methods (`CorrectExpense`, `RemoveExpense`) depend on `Items` being populated.
- **Detached entity on `SaveReportAsync`**: If the report was loaded from one DbContext scope and saved in another, EF will throw. Repository implementation must use the same `DbContext` instance within a request scope.
