# Implementation Plan — Task 1: Scaffold ExpenseReport Module Project

## 1. Technical Task Overview

Create the `ExpenseReport` classlib project under `expense-report/Modules/ExpenseReport/ExpenseReport/`, register it in the solution, wire it into `Expense.Api`, and provide the stub `AddExpenseReportModule` / `UseExpenseReportModule` extension methods that mirror the existing `AuthorizationModule` pattern. No domain logic yet — this task establishes the compile-time skeleton only.

---

## 2. Architectural & Scope Impact

- **Target Module**: `Modules/ExpenseReport/ExpenseReport`
- **Target Layers**: Module root only (`ExpenseReportModule.cs`, `.csproj`)
- **Shared Infrastructure Touched**: None
- **Files Modified Outside Module**: `Expense.Api/Expense.Api.csproj`, `expense-report.slnx`
- **EF Migrations Required**: No
- **DECISIONS.md Entries**: None

---

## 3. Step-by-Step Implementation Blueprint

### Step 1: Create project file

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/ExpenseReport.csproj`
- **Action**: Create
- **Design Specifications**:
  - SDK: `Microsoft.NET.Sdk`
  - `TargetFramework`: `net8.0`
  - `ImplicitUsings`: `enable`; `Nullable`: `enable`
  - `ProjectReference` to `../../../Expense.Shared/Expense.Shared.csproj`
  - No additional NuGet packages needed at this stage (all required packages flow through `Expense.Shared`)

---

### Step 2: Create module registration class

- **Target File**: `expense-report/Modules/ExpenseReport/ExpenseReport/ExpenseReportModule.cs`
- **Action**: Create
- **Design Specifications**:
  - Namespace: `ExpenseReport` (file-scoped)
  - `public static class ExpenseReportModule`
  - Method: `public static IServiceCollection AddExpenseReportModule(this IServiceCollection services, IConfiguration configuration)` — stub body, returns `services`
  - Method: `public static IApplicationBuilder UseExpenseReportModule(this IApplicationBuilder app)` — stub body, returns `app`
  - Usings: `Microsoft.AspNetCore.Builder`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.DependencyInjection`

---

### Step 3: Add project to solution

- **Target File**: `expense-report/expense-report.slnx`
- **Action**: Modify
- **Design Specifications**:
  - Add `<Folder Name="/Modules/ExpenseReport/">` block
  - Add `<Project Path="Modules/ExpenseReport/ExpenseReport/ExpenseReport.csproj" />` inside that folder

---

### Step 4: Add project reference to API host

- **Target File**: `expense-report/Expense.Api/Expense.Api.csproj`
- **Action**: Modify
- **Design Specifications**:
  - Add `<ProjectReference Include="..\Modules\ExpenseReport\ExpenseReport\ExpenseReport.csproj" />`

---

## 4. Security & Edge Cases

- No security surface at this step.
- Ensure the module namespace root is `ExpenseReport` (not `Modules.ExpenseReport`) — consistent with the `Authorization` module which uses `Authorization` as its root namespace.
