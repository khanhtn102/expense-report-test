# Tasks: UI Application

## Task Overview

| Task | Title | Est. | Dependencies |
|------|-------|------|-------------|
| 1 | Scaffold Angular 18 app and configure tooling | 1d | None |
| 2 | Set up Angular Material and app layout | 1d | Task 1 |
| 3 | Create core models and environment config | 0.5d | Task 1 |
| 4 | Create AuthService and token management | 1d | Task 3 |
| 5 | Create HTTP interceptor and route guards | 1d | Task 4 |
| 6 | Build login page | 1.5d | Task 2, Task 5 |
| 7 | Build register page | 0.5d | Task 6 |
| 8 | Build SSO callback page | 0.5d | Task 6 |
| 9 | Create ExpenseReportService and ExpenseItemService | 0.5d | Task 5 |
| 10 | Build expense report list page | 1d | Task 9 |
| 11 | Build expense report detail page with items | 1.5d | Task 10 |
| 12 | Build create/edit expense report dialog | 1d | Task 10 |
| 13 | Build add/edit expense item dialog | 1d | Task 11 |
| 14 | Build submit and reset report actions | 0.5d | Task 11 |
| 15 | Create AdminService | 0.5d | Task 5 |
| 16 | Build admin report list page | 1d | Task 15 |
| 17 | Build admin report detail with approve/reject | 1d | Task 16 |
| 18 | Add error handling and loading states | 1d | Task 14, Task 17 |

---

### Task 1: Scaffold Angular 18 app and configure tooling

- **Summary**: Create a new Angular 18 application using Angular CLI. Set up ESLint (via `angular-eslint`) and Prettier for code formatting and linting. Configure `proxy.conf.json` to proxy API calls to the backend during development.
- **Deliverable**: Working Angular 18 project with `ng lint` and `prettier --check` passing. Proxy config forwarding `/api/*` to `https://localhost:<port>`.
- **Dependencies**: None
- **Acceptance Criteria**:
  - Given a fresh clone, When `npm install && ng build` is run, Then the build succeeds with zero errors.
  - Given the project, When `ng lint` is run, Then ESLint checks pass.
  - Given the project, When `npx prettier --check "src/**/*.{ts,html,scss}"` is run, Then formatting checks pass.

---

### Task 2: Set up Angular Material and app layout

- **Summary**: Install Angular Material with a prebuilt theme. Create the root layout component with a navigation sidebar (or top nav bar) showing menu items based on user role. Include a toolbar with the app title and a logout button (visible when authenticated).
- **Deliverable**: `AppComponent` with `MatSidenav` or `MatToolbar` layout. Navigation shows "My Reports" for users and "Admin" section for admins. Unauthenticated users see only the login page.
- **Dependencies**: Task 1
- **Acceptance Criteria**:
  - Given an unauthenticated user, When the app loads, Then only the login page content is visible (no sidebar/nav).
  - Given an authenticated user with user scopes, When the app loads, Then the navigation shows "My Reports" menu item.
  - Given an authenticated user with admin scopes, When the app loads, Then the navigation shows both "My Reports" and "Admin" sections.

---

### Task 3: Create core models and environment config

- **Summary**: Create TypeScript interfaces matching all backend DTOs: `AuthenticationDto`, `TokenDto`, `IdentityDto`, `ExpenseReportSummaryDto`, `ExpenseReportDto`, `ExpenseItemDto`, `CreateExpenseReportRequest`, `UpdateExpenseReportRequest`, `AddExpenseItemRequest`, `UpdateExpenseItemRequest`, request types for auth endpoints. Configure `environment.ts` with `apiUrl` and Auth0 settings (`authorizeUri`, `clientId`, `redirectUri`).
- **Deliverable**: `src/app/core/models/` directory with all interfaces. `src/environments/environment.ts` with configuration.
- **Dependencies**: Task 1
- **Acceptance Criteria**:
  - Given the models directory, When reviewing the interfaces, Then every backend DTO has a corresponding TypeScript interface with matching property names.
  - Given `environment.ts`, Then `apiUrl` points to the backend base URL and Auth0 settings are configurable.

---

### Task 4: Create AuthService and token management

- **Summary**: Create `AuthService` in `src/app/core/auth/` that handles: (1) credential sign-in via `POST /api/auth/credential/signin`, (2) SSO redirect to Auth0 authorize URL, (3) SSO callback exchanging code via `POST /api/auth/signin`, (4) credential registration via `POST /api/auth/credential/register`, (5) token/session storage in `localStorage`, (6) fetching user scopes via `GET /api/auth/scopes`, (7) logout via `POST /api/auth/logout` + clearing storage, (8) exposing `isAuthenticated$` observable and `hasScope(scope)` method.
- **Deliverable**: `auth.service.ts` with all auth operations. Tokens stored under keys `access_token`, `id_token`, `session_id` in localStorage.
- **Dependencies**: Task 3
- **Acceptance Criteria**:
  - Given valid credentials, When `signIn(email, password)` is called, Then tokens and sessionId are stored in localStorage and `isAuthenticated$` emits `true`.
  - Given a successful SSO callback, When `exchangeCode(code)` is called, Then tokens and sessionId are stored.
  - Given an authenticated user, When `getScopes()` is called, Then the user's scopes are fetched and cached in memory.
  - Given an authenticated user, When `logout()` is called, Then localStorage is cleared, the backend is notified, and `isAuthenticated$` emits `false`.
  - Given `hasScope('expense-reports:approve')`, When the user has that scope, Then it returns `true`.

---

### Task 5: Create HTTP interceptor and route guards

- **Summary**: Create an HTTP interceptor that attaches `Authorization: Bearer <token>` and `X-Session-Id: <sessionId>` headers to all outgoing requests to the API URL. On 401 response, clear tokens and redirect to `/login`. Create two route guards: `AuthGuard` (checks `isAuthenticated`) and `ScopeGuard` (checks if user has a required scope via route data).
- **Deliverable**: `auth.interceptor.ts`, `auth.guard.ts`, `scope.guard.ts` in `src/app/core/auth/`.
- **Dependencies**: Task 4
- **Acceptance Criteria**:
  - Given an authenticated user, When any HTTP request is made, Then `Authorization` and `X-Session-Id` headers are attached.
  - Given a 401 response from the API, When the interceptor processes it, Then the user is redirected to `/login`.
  - Given an unauthenticated user, When navigating to a protected route, Then `AuthGuard` redirects to `/login`.
  - Given a user without admin scopes, When navigating to `/admin`, Then `ScopeGuard` redirects to the user dashboard.

---

### Task 6: Build login page

- **Summary**: Create the login page at route `/login` with: (1) an Angular Material card centered on the page, (2) a form with email and password fields using reactive forms, (3) a "Sign In" button that calls `AuthService.signIn()`, (4) a "Sign in with Google" button that calls `AuthService.ssoRedirect()`, (5) a "Create Account" link that navigates to `/register`, (6) error display for invalid credentials, (7) redirect to dashboard on success.
- **Deliverable**: `LoginComponent` at `/login` with credential form and SSO button.
- **Dependencies**: Task 2, Task 5
- **Acceptance Criteria**:
  - Given the login page, When a user enters valid credentials and clicks "Sign In", Then they are authenticated and redirected to the dashboard.
  - Given the login page, When a user clicks "Sign in with Google", Then the browser redirects to the Auth0 authorize URL.
  - Given invalid credentials, When "Sign In" is clicked, Then an error message is displayed on the form.
  - Given the login page, When "Create Account" is clicked, Then the user navigates to `/register`.

---

### Task 7: Build register page

- **Summary**: Create the register page at route `/register` with: (1) an Angular Material card with email and password fields, (2) password validation (min 8 chars, uppercase, lowercase, digit — matching backend rules), (3) a confirm password field, (4) a "Register" button that calls `POST /api/auth/credential/register`, (5) success message with redirect to `/login`, (6) error handling for "user not found" (display: "Contact your administrator to create your account first").
- **Deliverable**: `RegisterComponent` at `/register`.
- **Dependencies**: Task 6
- **Acceptance Criteria**:
  - Given the register page, When a user enters a valid email and matching passwords, Then registration succeeds and the user is redirected to `/login` with a success message.
  - Given a password that doesn't meet requirements, Then validation errors are shown inline before submission.
  - Given an email not in the system, When registration is attempted, Then an error message "Contact your administrator" is shown.

---

### Task 8: Build SSO callback page

- **Summary**: Create a callback page at route `/auth/callback` that: (1) reads the `code` query parameter, (2) calls `AuthService.exchangeCode(code)`, (3) on success fetches scopes and redirects to dashboard, (4) on failure redirects to `/login` with an error. Use `replaceUrl: true` to prevent the code from staying in browser history.
- **Deliverable**: `CallbackComponent` at `/auth/callback`.
- **Dependencies**: Task 6
- **Acceptance Criteria**:
  - Given a valid authorization code in the URL, When the callback page loads, Then the code is exchanged, tokens are stored, and the user is redirected to the dashboard.
  - Given an invalid or expired code, When the callback page loads, Then the user is redirected to `/login` with an error message.
  - Given a successful callback, When checking browser history, Then the callback URL with the code is not in the history.

---

### Task 9: Create ExpenseReportService and ExpenseItemService

- **Summary**: Create Angular services that wrap all expense report and expense item API calls. `ExpenseReportService`: `list(status?)`, `getById(id)`, `create(request)`, `update(id, request)`, `delete(id)`, `submit(id)`, `reset(id)`. `ExpenseItemService`: `add(reportId, request)`, `update(reportId, itemId, request)`, `delete(reportId, itemId)`. All methods return typed Observables.
- **Deliverable**: `expense-report.service.ts` and `expense-item.service.ts` in `src/app/core/api/`.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given `ExpenseReportService.list()`, When called without a status, Then `GET /api/expense-reports` is called.
  - Given `ExpenseReportService.list('Submitted')`, When called, Then `GET /api/expense-reports?status=Submitted` is called.
  - Given `ExpenseItemService.add(reportId, request)`, When called, Then `POST /api/expense-reports/{reportId}/items` is called with the request body.

---

### Task 10: Build expense report list page

- **Summary**: Create the report list page at route `/reports` (guarded by `AuthGuard` + `ScopeGuard` for `expense-reports:read`). Display reports in an Angular Material table with columns: Title, Status, Total Amount, Created Date. Include a status filter dropdown (All, Draft, Submitted, Approved, Rejected). Add a "New Report" button. Status column uses colored chips (Draft=grey, Submitted=blue, Approved=green, Rejected=red). Clicking a row navigates to the report detail page.
- **Deliverable**: `ReportListComponent` at `/reports`.
- **Dependencies**: Task 9
- **Acceptance Criteria**:
  - Given an authenticated user, When navigating to `/reports`, Then their expense reports are listed in a table.
  - Given the report list, When a status filter is selected, Then only reports with that status are shown.
  - Given the report list, When "New Report" is clicked, Then a create report dialog opens.
  - Given the report list, When a row is clicked, Then the user navigates to `/reports/{id}`.

---

### Task 11: Build expense report detail page with items

- **Summary**: Create the report detail page at route `/reports/:id` (guarded by `AuthGuard` + `ScopeGuard`). Display: report title, description, status chip, total amount, created/updated dates. Below, show an expense items table with columns: Category, Merchant, Amount, Currency, Transaction Date, Actions. If status is `Draft`, show action buttons for editing items and add item. If `Rejected`, show a "Reset to Draft" button.
- **Deliverable**: `ReportDetailComponent` at `/reports/:id`.
- **Dependencies**: Task 10
- **Acceptance Criteria**:
  - Given a report ID, When navigating to `/reports/{id}`, Then the report details and its items are displayed.
  - Given a `Draft` report, When viewing the detail, Then "Add Item", "Edit", and "Delete" buttons are visible on items.
  - Given a `Submitted` or `Approved` report, When viewing the detail, Then item action buttons are hidden.
  - Given a `Rejected` report, When viewing the detail, Then a "Reset to Draft" button is visible.

---

### Task 12: Build create/edit expense report dialog

- **Summary**: Create a dialog component for creating and editing expense reports. Fields: Title (required, max 100 chars), Description (optional, textarea). For create, call `POST /api/expense-reports`. For edit, call `PUT /api/expense-reports/{id}`. Close dialog and refresh the list on success.
- **Deliverable**: `ReportFormDialogComponent` used by both list and detail pages.
- **Dependencies**: Task 10
- **Acceptance Criteria**:
  - Given the "New Report" button is clicked, When the dialog opens, Then the form is empty and the title says "Create Report".
  - Given the "Edit" button on a report, When the dialog opens, Then the form is pre-filled and the title says "Edit Report".
  - Given a valid form, When "Save" is clicked, Then the API is called and the dialog closes.
  - Given an empty title, When "Save" is clicked, Then a validation error is shown.

---

### Task 13: Build add/edit expense item dialog

- **Summary**: Create a dialog component for adding and editing expense items. Fields: Amount (required, number), Currency (required, text or dropdown), Category (required, text or dropdown), Merchant Name (required, text), Transaction Date (required, date picker). For add, call `POST /api/expense-reports/{reportId}/items`. For edit, call `PUT /api/expense-reports/{reportId}/items/{itemId}`.
- **Deliverable**: `ItemFormDialogComponent`.
- **Dependencies**: Task 11
- **Acceptance Criteria**:
  - Given the "Add Item" button is clicked, When the dialog opens, Then the form is empty.
  - Given the "Edit" button on an item, When the dialog opens, Then the form is pre-filled.
  - Given a valid form, When "Save" is clicked, Then the API is called and the item list refreshes.
  - Given a negative amount, When "Save" is clicked, Then a validation error is shown.

---

### Task 14: Build submit and reset report actions

- **Summary**: Add "Submit Report" button on the detail page (visible when status is `Draft` and report has at least one item). Add "Reset to Draft" button (visible when status is `Rejected`). Both trigger confirmation dialogs before calling the API. After success, refresh the report detail to show the updated status.
- **Deliverable**: Submit and reset buttons on `ReportDetailComponent` with confirmation dialogs.
- **Dependencies**: Task 11
- **Acceptance Criteria**:
  - Given a `Draft` report with items, When "Submit" is clicked and confirmed, Then `POST /api/expense-reports/{id}/submit` is called and status updates to `Submitted`.
  - Given a `Draft` report with no items, Then the "Submit" button is disabled.
  - Given a `Rejected` report, When "Reset to Draft" is clicked and confirmed, Then `POST /api/expense-reports/{id}/reset` is called and status updates to `Draft`.

---

### Task 15: Create AdminService

- **Summary**: Create `AdminService` in `src/app/core/api/` that wraps admin API calls: `listAll(status?)` → `GET /api/admin/expense-reports`, `getById(id)` → `GET /api/admin/expense-reports/{id}`, `approve(id)` → `POST /api/admin/expense-reports/{id}/approve`, `reject(id)` → `POST /api/admin/expense-reports/{id}/reject`.
- **Deliverable**: `admin.service.ts` in `src/app/core/api/`.
- **Dependencies**: Task 5
- **Acceptance Criteria**:
  - Given `AdminService.listAll('Submitted')`, When called, Then `GET /api/admin/expense-reports?status=Submitted` is called.
  - Given `AdminService.approve(id)`, When called, Then `POST /api/admin/expense-reports/{id}/approve` is called.

---

### Task 16: Build admin report list page

- **Summary**: Create the admin report list page at route `/admin/reports` (guarded by `AuthGuard` + `ScopeGuard` for `expense-reports:read-all`). Display all reports in an Angular Material table with columns: Title, Owner, Status, Total Amount, Submitted Date. Include status filter. Default to showing `Submitted` reports. Clicking a row navigates to the admin detail page.
- **Deliverable**: `AdminReportListComponent` at `/admin/reports`.
- **Dependencies**: Task 15
- **Acceptance Criteria**:
  - Given an admin user, When navigating to `/admin/reports`, Then all expense reports are listed.
  - Given the admin list, When the page loads, Then the default filter is "Submitted".
  - Given the admin list, When a row is clicked, Then the admin navigates to `/admin/reports/{id}`.

---

### Task 17: Build admin report detail with approve/reject

- **Summary**: Create the admin report detail page at route `/admin/reports/:id` (guarded by admin scope). Display report info and items (read-only). Show "Approve" and "Reject" buttons (visible only when status is `Submitted`). Both trigger confirmation dialogs. After success, refresh the page and show updated status.
- **Deliverable**: `AdminReportDetailComponent` at `/admin/reports/:id`.
- **Dependencies**: Task 16
- **Acceptance Criteria**:
  - Given a `Submitted` report, When "Approve" is clicked and confirmed, Then the report status changes to `Approved`.
  - Given a `Submitted` report, When "Reject" is clicked and confirmed, Then the report status changes to `Rejected`.
  - Given an `Approved` or `Rejected` report, Then the approve/reject buttons are hidden.

---

### Task 18: Add error handling and loading states

- **Summary**: Add a global error handling strategy: (1) toast/snackbar notifications for API errors using `MatSnackBar`, (2) loading spinners on pages while data is fetching, (3) empty state messages when lists have no data ("No expense reports found"), (4) form-level error display for validation failures from the API (e.g., business rule violations).
- **Deliverable**: Snackbar error notifications, loading spinners on all data pages, empty states on list pages.
- **Dependencies**: Task 14, Task 17
- **Acceptance Criteria**:
  - Given an API error, When any HTTP request fails (except 401), Then a snackbar with the error message is shown.
  - Given a page loading data, When the API call is in progress, Then a spinner is shown.
  - Given an empty report list, When the page loads, Then a "No reports found" message is displayed.

---

## Dependency Graph

```text
Phase 1 (parallel):
  Task 1: Scaffold app + tooling
                │
Phase 2 (parallel):
  Task 2: Material + layout ──────┐
  Task 3: Models + env config ──┐ │
                                │ │
Phase 3:                        ▼ │
  Task 4: AuthService ───────┐   │
                              │   │
Phase 4:                      ▼   │
  Task 5: Interceptor + guards ──┐│
                              │  ││
Phase 5 (parallel):           │  ▼▼
  Task 9: Report services     Task 6: Login page
  Task 15: Admin service      │         │
         │                    ▼         ▼
Phase 6 (parallel):     Task 7: Register  Task 8: Callback
  Task 10: Report list
  Task 16: Admin list
         │           │
Phase 7 (parallel):  │
  Task 11: Report detail    Task 17: Admin detail
  Task 12: Report form
         │
Phase 8 (parallel):
  Task 13: Item form
  Task 14: Submit/reset
         │              │
Phase 9: ▼              ▼
  Task 18: Error handling + loading
```

**Parallelizable groups:**

- **Group A** (no deps): Task 1
- **Group B** (after Task 1): Task 2, Task 3
- **Group C** (after Task 3): Task 4
- **Group D** (after Task 4): Task 5
- **Group E** (after Task 5 + Task 2): Task 6, Task 9, Task 15
- **Group F** (after Task 6): Task 7, Task 8
- **Group G** (after Task 9): Task 10; (after Task 15): Task 16
- **Group H** (after Task 10): Task 11, Task 12; (after Task 16): Task 17
- **Group I** (after Task 11): Task 13, Task 14
- **Group J** (after Task 14 + Task 17): Task 18

**Total estimated effort:** ~15 days (single developer), ~8 days with parallelization.
