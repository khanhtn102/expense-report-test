# Release Notes

## v1.1.0 — 2026-03-25

### Code Formatting & Linting

- Added **StyleCop.Analyzers** and **SonarAnalyzer.CSharp** to all .NET projects via `Directory.Build.props`
- Added `.editorconfig` with C# coding style rules (naming, indentation, using placement)
- `dotnet format` enforces formatting on the backend; `EnforceCodeStyleInBuild` is enabled
- Added **ESLint** (via `angular-eslint`) and **Prettier** to the Angular project
- Frontend formatting: `npm run lint` and `npm run format:check`

### UI Application

- New **Angular 18** frontend in `expense-report-ui/`
- **Angular Material** for UI components (tables, dialogs, cards, toolbars)
- **Login page** with email/password sign-in and SSO via Auth0
- **Register page** with password validation matching backend rules
- **SSO callback page** for Auth0 authorization code exchange
- **Expense report list** with status filter and colored status chips
- **Expense report detail** with items table, add/edit/delete items
- **Create/edit report** and **add/edit item** dialogs
- **Submit** and **Reset to Draft** actions with confirmation dialogs
- **Admin report list** with default "Submitted" filter
- **Admin report detail** with approve/reject actions
- **Role-based navigation** — sidebar shows menu items based on user scopes
- **Auth interceptor** attaches `Authorization` and `X-Session-Id` headers
- **Route guards** for authentication and scope-based access control
- **Global error handling** with snackbar notifications and loading spinners

### Docker Compose

- Added **Dockerfile** for the .NET 8 backend (aspnet runtime image)
- Added **Dockerfile** for the Angular frontend (nginx serving static files)
- **nginx reverse proxy** routes `/api/` from frontend to backend container
- Added **health check** on SQL Server — backend waits until database is ready
- Added `.env.example` with all required configuration variables
- **Seed data** creates two default accounts on first startup:
  - Admin: `admin@gmail.com` / `Qwer123!@#`
  - User: `user@gmail.com` / `Qwer123!@#`
