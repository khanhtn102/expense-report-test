# Implementation Plan — Task 3: Define Repository Interfaces

## 1. Technical Task Overview

Define `IExpenseReportRepository` in the Domain layer with business-intent method signatures covering all persistence and query needs for the `ExpenseReport` aggregate. No EF Core types in the interface. This interface is the only persistence contract the Application layer depends on.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: `Domain/Repositories/`
- **Shared Infrastructure Touched**: None
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create repository interface

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/Domain/Repositories/IExpenseReportRepository.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport.Domain.Repositories` (file-scoped)
  - `public interface IExpenseReportRepository`
  - Methods:

    ```
    // Load a report with its items — for any user (admin queries, ownership checked in handler)
    Task<ExpenseReport?> FindReportByIdAsync(Guid id, CancellationToken ct);

    // Load a report with its items — pre-scoped to userId (user queries)
    Task<ExpenseReport?> FindReportByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct);

    // List reports for a specific user; optional status filter
    Task<IReadOnlyList<ExpenseReport>> ListReportsByUserAsync(Guid userId, ReportStatus? status, CancellationToken ct);

    // List all reports across all users (admin); optional status filter
    Task<IReadOnlyList<ExpenseReport>> ListAllReportsAsync(ReportStatus? status, CancellationToken ct);

    // Persist a new or modified report (insert or update via EF tracking)
    Task SaveReportAsync(ExpenseReport report, CancellationToken ct);

    // Hard-delete a report and cascade its items
    Task DeleteReportAsync(ExpenseReport report, CancellationToken ct);
    ```

  - All methods accept `CancellationToken ct`
  - Return types use only domain model types (`ExpenseReport`, `ReportStatus`) and primitives — no EF Core types

---

## 4. Security & Edge Cases

- `FindReportByIdAndUserAsync` exists to make ownership enforcement a single DB-level predicate — avoids a two-step load + check in every handler.
- `FindReportByIdAsync` (unscoped) is used only by admin command handlers and must not appear in user-facing command handlers.
- Both `FindReport*` methods return `null` instead of throwing — callers are responsible for throwing `NotFoundException`.
- `SaveReportAsync` handles both insert (new aggregate) and update (tracked entity) — the implementation relies on EF Core change tracking.
