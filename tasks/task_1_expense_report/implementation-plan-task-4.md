# Implementation Plan — Task 4: DbContext, EF Model Builders & Migration

## 1. Technical Task Overview

Create the `ExpenseReportContext` (internal, `expense_report` schema), EF Fluent API model builders for `ExpenseReport` and `ExpenseItem`, configure `OutboxMessages`, add optimistic concurrency on `ExpenseReport`, and generate the `Init` EF Core migration.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Infrastructure/` (DbContext, ModelBuilders), `Migrations/`
- **Shared Infrastructure Touched**: `Expense.Shared.Data.Outbox` (`OutboxMessageBuilder`)
- **EF Migrations Required**: Yes — `ExpenseReportContext`, migration name `Init`
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create ExpenseReportContext

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Infrastructure/ExpenseReportContext.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Infrastructure` (file-scoped)
  - `internal sealed class ExpenseReportContext : DbContext`
  - Constructor: `public ExpenseReportContext(DbContextOptions<ExpenseReportContext> options) : base(options)`
  - `DbSet<ExpenseReport> ExpenseReports`
  - `DbSet<ExpenseItem> ExpenseItems`
  - `OnModelCreating`: call `modelBuilder.HasDefaultSchema("expense_report")`, then `modelBuilder.ApplyConfiguration(new ExpenseReportBuilder())`, `modelBuilder.ApplyConfiguration(new ExpenseItemBuilder())`, `modelBuilder.BuildOutboxMessage()`

---

### Step 2: Create ExpenseReport model builder

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Infrastructure/ModelBuilders/ExpenseReportBuilder.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Infrastructure.ModelBuilders` (file-scoped)
  - `internal sealed class ExpenseReportBuilder : IEntityTypeConfiguration<ExpenseReport>`
  - `Configure(EntityTypeBuilder<ExpenseReport> builder)` intent:
    - Table: `ExpenseReports`
    - PK: `Id` (Guid)
    - `UserId`: required, non-nullable
    - `Title`: required, max length 200
    - `Description`: optional, max length 1000
    - `Status`: stored as string (`HasConversion<string>()`), required
    - `TotalAmount`: column type `decimal(18,2)`, required
    - `RowVersion`: `IsConcurrencyToken()`, `ValueGeneratedOnAddOrUpdate()` — maps to SQL Server `rowversion` / `timestamp` column type
    - Navigation: `HasMany(r => r.Items).WithOne().HasForeignKey(i => i.ReportId).OnDelete(DeleteBehavior.Cascade)`
    - Index on `UserId` for list-by-user queries
    - Index on `Status` for filter queries

---

### Step 3: Create ExpenseItem model builder

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Infrastructure/ModelBuilders/ExpenseItemBuilder.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Infrastructure.ModelBuilders` (file-scoped)
  - `internal sealed class ExpenseItemBuilder : IEntityTypeConfiguration<ExpenseItem>`
  - `Configure(EntityTypeBuilder<ExpenseItem> builder)` intent:
    - Table: `ExpenseItems`
    - PK: `Id` (Guid)
    - `ReportId`: required FK (configured via parent side)
    - `Amount`: column type `decimal(18,2)`, required
    - `Currency`: required, max length 3 (ISO 4217)
    - `Category`: required, max length 100
    - `MerchantName`: required, max length 200
    - `TransactionDate`: column type `date`

---

### Step 4: Generate EF Core migration

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Migrations/` (auto-generated)
- **Action**: Run CLI command — do not hand-write
- **Design Specifications**:
  - Command (run from `expense-report/` directory):
    ```
    dotnet ef migrations add Init \
      --project Modules/ExpenseReport/ExpenseReport \
      --startup-project Expense.Api \
      --context ExpenseReportContext
    ```
  - Verify generated migration creates:
    - `expense_report.ExpenseReports` with `RowVersion` column
    - `expense_report.ExpenseItems` with FK to `ExpenseReports` + `CASCADE` delete
    - `expense_report.OutboxMessages`
    - `expense_report.__EFMigrationsHistory`

---

## 4. Security & Edge Cases

- **Concurrency**: `RowVersion` on `ExpenseReport` prevents lost-update on concurrent approve + reject. EF Core will throw `DbUpdateConcurrencyException` on the second writer — surface as HTTP 409 via global exception middleware.
- **EF tracking**: `Items` navigation must be `private List<ExpenseItem> _items` with EF backing field configured (`UsePropertyAccessMode(PropertyAccessMode.Field)` or `HasField("_items")`). This keeps the aggregate's collection private while allowing EF to populate it.
- **Cascade delete**: Configured on the EF side (`OnDelete(DeleteBehavior.Cascade)`); SQL Server DDL should emit `ON DELETE CASCADE` — verify in generated migration SQL.
- **Schema isolation**: `expense_report` schema must not overlap with `authorization` schema — confirmed by separate `DbContext` per module.
