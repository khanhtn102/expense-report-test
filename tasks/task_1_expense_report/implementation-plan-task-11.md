# Implementation Plan — Task 11: Register Module in Program.cs & Validate Integration

## 1. Technical Task Overview

Wire the `ExpenseReport` module into the `Expense.Api` host by adding its assembly to the three `WithAssemblies` registration calls, calling `AddExpenseReportModule` / `UseExpenseReportModule`, verifying the API starts cleanly, and confirming the `expense_report` schema is auto-migrated on boot.

---

## 2. Architectural & Scope Impact

- **Target Module**: N/A (host configuration only)
- **Target Layers**: `Expense.Api/Program.cs`, `Expense.Api/Expense.Api.csproj`
- **Shared Infrastructure Touched**: None
- **EF Migrations Required**: No (migration runs automatically via `UseMigration<ExpenseReportContext>()` at startup)
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Add AutoMapper profile registration

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/ExpenseReportModule.cs`
- **Action**: Modify
- **Design Specifications**:
  - In `AddExpenseReportModule`, add: `services.AddAutoMapper(typeof(AutoMapperExpenseReportProfile))`
  - This was left as a TODO comment in Task 5 — now add the actual call

---

### Step 2: Register module in Program.cs

- **Target File**: `expense-report/Expense.Api/Program.cs`
- **Action**: Modify
- **Design Specifications**:
  - Declare assembly variable: `var expenseReportAssembly = typeof(ExpenseReportModule).Assembly;`
  - Add assembly to the three shared registrations:
    - `builder.Services.AddCarterWithAssemblies(..., expenseReportAssembly)`
    - `builder.Services.AddMediatRWithAssemblies(builder.Configuration, ..., expenseReportAssembly)`
    - `builder.Services.AddMassTransitWithAssemblies(builder.Configuration, ..., expenseReportAssembly)`
  - Register module services: `builder.Services.AddExpenseReportModule(builder.Configuration)`
  - Apply module (after `UseAuthorization()`): `app.UseExpenseReportModule()`
  - Required `using`: `using ExpenseReport;`
  - Registration order must follow the existing pattern:
    ```
    // 1. Assembly declarations
    // 2. AddCarterWithAssemblies / AddMediatRWithAssemblies / AddMassTransitWithAssemblies
    // 3. Add<Name>Module() calls
    // 4. Middleware: UseAuthentication → UseMiddleware<SessionValidationMiddleware> → UseAuthorization
    // 5. Use<Name>Module() calls
    ```

---

### Step 3: Add ProjectReference to Expense.Api

- **Target File**: `expense-report/Expense.Api/Expense.Api.csproj`
- **Action**: Verify (should already be present from Task 1 Step 4)
- **Design Specifications**:
  - Confirm `<ProjectReference Include="..\Modules\ExpenseReport\ExpenseReport\ExpenseReport.csproj" />` exists

---

### Step 4: Validate startup & migration

- **Action**: Run / verify (no file creation)
- **Design Specifications**:
  - Run `dotnet build` — zero errors
  - Run `dotnet run --project Expense.Api` — no startup exceptions
  - Verify Swagger UI lists all expense endpoints under tags `Expense Reports`, `Expense Items`, `Admin - Expense Reports`
  - Verify `expense_report.__EFMigrationsHistory`, `expense_report.ExpenseReports`, `expense_report.ExpenseItems`, `expense_report.OutboxMessages` tables exist in DB after first run

---

## 4. Security & Edge Cases

- **Middleware order**: `UseExpenseReportModule()` must be called after `app.UseAuthorization()` (migrations are applied; Carter routes are registered by `UseRouting`/`MapCarter` which is handled by `AddCarterWithAssemblies`). Calling `Use<Name>Module()` before authentication middleware could expose endpoints without protection.
- **Assembly scan**: `AddMediatRWithAssemblies` scans for `ICommandHandler<T>` and `IQueryHandler<T,R>` in the registered assemblies. If `expenseReportAssembly` is missing, all expense commands/queries will throw `InvalidOperationException: No handlers for X` at runtime.
- **AutoMapper profile registration**: `AddAutoMapper(typeof(AutoMapperExpenseReportProfile))` must be called in `AddExpenseReportModule` — not in `Program.cs` — to keep module encapsulation. Calling it in `Program.cs` would leak module internals into the host.
- **MassTransit scan**: `AddMassTransitWithAssemblies` scans for consumers. If the `ExpenseReport` module has no MassTransit consumers at this stage, the scan is a no-op — no harm done.
