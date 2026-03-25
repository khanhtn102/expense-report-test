# Expense Report

A modular monolith REST API + Angular 18 frontend for managing employee expense reports. Built with ASP.NET Core 8, EF Core, CQRS/MediatR, Carter, and Auth0 for identity.

---

## Prerequisites

| Tool | Version |
| --- | --- |
| .NET SDK | 8.0+ |
| Node.js | 20+ |
| Docker / Podman | any recent version |
| Auth0 tenant | free tier sufficient (optional — credential login works without it) |

---

## Quick Start

### 1. Set up environment

```bash
cp .env.example .env
```

Edit `.env` and fill in your credentials. For local development without Auth0, only `DB_SA_PASSWORD` and `JWT_*` values are required.

### 2. Start all containers

```bash
docker compose up --build
```

This starts:

| Service | URL | Description |
| --- | --- | --- |
| Frontend | `http://localhost:4200` | Angular 18 app via nginx |
| Backend API | `http://localhost:5000` | .NET 8 API |
| Swagger | `http://localhost:5000/swagger` | API documentation |
| SQL Server | `localhost:1433` | Database |
| Service Bus | `localhost:5672` | Azure Service Bus emulator |

EF Core migrations run automatically on startup — no manual `dotnet ef` step needed.

### Default accounts

Two accounts are seeded on first startup with credentials ready to use:

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@gmail.com` | `Qwer123!@#` |
| User | `user@gmail.com` | `Qwer123!@#` |

The admin account has both admin and user scopes (can manage reports and approve/reject). The user account has user scopes only.

### 3. Stop

```bash
# Stop containers
docker compose down

# Stop and reset database
docker compose down -v
```

---

## Local Development (without Docker)

### 1. Start infrastructure only

```bash
docker compose up sqlserver servicebus-emulator -d
```

### 2. Run the API

```bash
cd expense-report
dotnet run --project Expense.Api
```

### 3. Run the UI

```bash
cd expense-report-ui
npm install
npm start
```

The Angular dev server starts at `http://localhost:4200` with a proxy forwarding `/api` to the backend.

---

## Angular UI

The frontend is an Angular 18 application with Angular Material, located in `expense-report-ui/`.

### Code quality

```bash
cd expense-report-ui

# Lint
npm run lint

# Format check
npm run format:check

# Auto-format
npm run format
```

### Project structure

```text
expense-report-ui/
├── src/app/
│   ├── core/
│   │   ├── auth/               # AuthService, interceptor, guards
│   │   ├── api/                # ExpenseReportService, ExpenseItemService, AdminService
│   │   └── models/             # TypeScript interfaces matching backend DTOs
│   ├── features/
│   │   ├── auth/               # Login, register, SSO callback pages
│   │   ├── expense-reports/    # Report list, detail, form dialogs, item dialogs
│   │   └── admin/              # Admin report list, detail with approve/reject
│   └── shared/                 # Layout component (toolbar, sidenav)
├── src/environments/           # Environment config (apiUrl, Auth0 settings)
└── proxy.conf.json             # Dev proxy: /api → backend
```

### Key conventions

- **Standalone components** — no NgModules
- **Reactive forms** for all form inputs
- **Angular Material** for UI components (tables, dialogs, cards, snackbars)
- **Functional guards and interceptors** — `authGuard`, `scopeGuard`, `authInterceptor`
- **Scope-based route protection** — routes use `data: { scope: 'expense-reports:read' }` for `ScopeGuard`
- **Environment-based API URL** — all services use `environment.apiUrl` prefix

---

## Running Tests

```bash
# All tests
dotnet test

# Unit tests only (no dependencies required)
dotnet test Tests/UnitTests/Expense.Domain.Tests

# Integration tests (no external dependencies — SQLite in-memory)
dotnet test Tests/IntegrationTests/Expense.Api.Tests

# Architecture enforcement tests
dotnet test Tests/IntegrationTests/Expense.Architecture.Tests
```

> Integration tests use SQLite and a fake auth scheme — they do **not** require Docker or Auth0.

---

## Architecture Overview

The solution is a **modular monolith**: a single deployable binary composed of self-contained domain modules. Each module owns its database schema, EF Core context, migrations, CQRS handlers, and Carter endpoints.

```
expense-report/
├── Expense.Api/                    # Host — bootstraps modules, middleware, Swagger
├── Expense.Shared/                 # Cross-cutting: outbox, interceptors, behaviors, exceptions
├── Expense.Shared.Contracts/       # CQRS interfaces (ICommand<T>, IQuery<T>, handlers)
├── Expense.Shared.Messaging/       # MassTransit + Azure Service Bus registration
└── Modules/
    ├── Authorization/              # Auth0 sign-in, sessions, users, roles, scopes
    └── ExpenseReport/              # Expense reports and items, state machine, approval flow
```

### Request flow

```
HTTP Request
  → SessionValidationMiddleware   (validates X-Session-Id in IMemoryCache)
  → Carter endpoint               (maps route, extracts userId from JWT claims)
  → MediatR Send(command/query)
  → ValidationBehavior            (FluentValidation, runs before handler)
  → ICommandHandler / IQueryHandler
  → Repository (EF Core)
  → SQL Server
```

### State machine

```
DRAFT ──[Submit]──► SUBMITTED ──[Approve]──► APPROVED (terminal)
                          │
                      [Reject]
                          │
                          ▼
                       REJECTED ──[ResetToDraft]──► DRAFT
```

Transitions are enforced inside the `ExpenseReport` aggregate — invalid transitions throw `BusinessException` → 400.

### Key design decisions

See [DECISIONS.md](DECISIONS.md) for the full rationale behind:
- `REJECTED → DRAFT` (two-step re-submit)
- SSO via Auth0 over self-managed credentials
- Modular monolith over microservices or a flat CRUD service

### RBAC

Scope-based authorization is enforced on every endpoint via `ScopeAuthorizationHandler`. Scopes are resolved from the `authorization` schema (User → Role → Function) and cached per user for 30 minutes. Seed data is inserted on startup (`AuthorizationDataSeeder`).

| Scope group | Operations |
|---|---|
| `expense-reports:*` | User CRUD + submit + reset |
| `expense-items:*` | User item CRUD |
| `expense-reports:read-all`, `approve`, `reject` | Admin operations |

---

## AI-Assisted Development Workflow

This project is set up for [Claude Code](https://claude.ai/code) with a structured three-step workflow. Each step is a slash command that invokes a purpose-built prompt stored in `.claude/commands/`.

### Setup Claude Code

Install Claude Code and open the repo root:

```bash
npm install -g @anthropic-ai/claude-code
cd expense-report-project
claude
```

---

### Step 1 — Analyze a backlog item

```text
/analyze-task <description or @path/to/requirement.md>
```

**What it does:** Acts as a Technical Project Manager. Reads the backlog item, cross-references the architecture in `CLAUDE.md`, and produces two files inside `tasks/TASK_<N>_<Name>/`:

- `analysis-<name>.md` — feature overview, scope boundaries (in/out), Mermaid flow diagrams, technical impact, risks, and phased rollout strategy.
- `tasks-<name>.md` — sequenced task breakdown following INVEST principles, each with a concrete deliverable and Given/When/Then acceptance criteria.

**Example:**

```text
/analyze-task @tasks/task_1_expense_report/expense_report_requirement.md
```

---

### Step 2 — Plan the implementation

```text
/implementation-plan-task @tasks/TASK_<N>_<Name>/tasks-<name>.md
```

**What it does:** Acts as a Principal .NET Architect. Reads the task breakdown from Step 1 and produces a file-by-file implementation blueprint for each task:

- `implementation-plan-task-<N>.md` — exact files to create or modify (ordered Domain → Command/Query → Infrastructure → API), class/record signatures, DTO shapes, EF Fluent API intent, Carter route definitions, state machine guard logic. No raw implementation code — strictly a plan.

**Example:**

```text
/implementation-plan-task @tasks/task_1_expense_report/tasks-expense-report.md
```

To plan a specific task number only:

```text
/implementation-plan-task @tasks/task_1_expense_report/tasks-expense-report.md  create the plan for task 3
```

---

### Step 3 — Implement

Once a plan exists, tell Claude to execute it:

```text
implement task <N> @tasks/TASK_<N>_<Name>/implementation-plan-task-<N>.md
```

**What it does:** Generates the actual production code — domain models, CQRS handlers, repositories, Carter endpoints, EF model builders, and migrations — following the architecture rules enforced in `.claude/rules/`.

**Example:**

```text
implement task 1 @tasks/task_1_expense_report/implementation-plan-task-1.md
```

---

### Rules enforced automatically

Claude Code loads the following rules from `.claude/rules/` on every session. They apply to all code generation without needing to state them explicitly:

| Rule file | Enforces |
|---|---|
| `clean-architecture.md` | Layer dependency rules, module structure, test project layout |
| `domain-driven-design.md` | Aggregate factory methods, entity/value object patterns, repository naming |
| `coding-style-csharp.md` | Microsoft C# conventions, file-scoped namespaces, sealed classes |
| `api.md` | Carter endpoint patterns, auth requirements, response conventions |
| `testing.md` | xUnit naming, unit vs integration scope, priority coverage scenarios |
| `conventional-commits.md` | Commit message format, type/scope vocabulary |
| `object-calisthenics.md` | One level of indentation, no else, first-class collections, small entities |
| `follow-up-question.md` | Claude must reach 97% confidence before generating code — asks clarifying questions first |
| `angular-developer.md` | Angular best practices, component/signal/form patterns, routing, DI, testing, and reference docs |
| `angular-new-app.md` | Angular CLI project scaffolding workflow, `ng new` execution rules, code generation conventions |

---

## EF Core Migrations

```bash
# Add a new migration (run from expense-report/ directory)
dotnet ef migrations add <MigrationName> \
  --project Modules/<Name>/<Name> \
  --startup-project Expense.Api \
  --context <Name>Context

# Migrations are applied automatically on startup via UseMigration<TContext>()
```
