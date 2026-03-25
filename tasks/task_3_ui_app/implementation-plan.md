# Implementation Plan: UI Application (Angular 18)

## 1. Technical Overview

Build an Angular 18 SPA consuming the expense-report API. The app needs:
- Dual authentication (credential + Auth0 SSO with Google)
- Scope-based route guards (user vs admin views)
- Full expense report CRUD with item management
- Admin approve/reject workflow
- Angular Material UI with a prebuilt theme

No backend changes required. This is a pure frontend project.

## 2. Architectural Impact

- **Target**: New Angular 18 project at `expense-report-ui/` (sibling to `expense-report/`)
- **Backend Changes**: None
- **DECISIONS.md Entry**: ADR-006 — Angular 18 chosen per requirement (not latest) with Angular Material as default theme

## 3. Step-by-Step Implementation Blueprint

---

### Step 1: Scaffold Angular 18 project

- **Action**: Run Angular CLI
- **Commands**:
  ```
  npx @angular/cli@18 new expense-report-ui --routing --style=scss --ssr=false --interactive=false
  ```
- **Post-scaffold**:
  - Delete default boilerplate content from `app.component.html`
  - Verify `ng build` succeeds

---

### Step 2: Configure ESLint and Prettier

- **Action**: Install and configure
- **Packages**:
  ```
  ng add @angular-eslint/schematics
  npm install -D prettier eslint-config-prettier eslint-plugin-prettier
  ```
- **Files to create/modify**:
  - `.prettierrc` — `{ "singleQuote": true, "trailingComma": "es5", "printWidth": 100, "semi": true }`
  - `.prettierignore` — `dist, node_modules, coverage`
  - `.eslintrc.json` — extend with `plugin:prettier/recommended`
  - `package.json` — add scripts: `"lint": "ng lint"`, `"format": "prettier --write \"src/**/*.{ts,html,scss}\""`, `"format:check": "prettier --check \"src/**/*.{ts,html,scss}\""`

---

### Step 3: Configure dev proxy

- **Target File**: `expense-report-ui/proxy.conf.json`
- **Action**: Create
- **Design**:
  ```
  /api/* → http://localhost:5000 (or the backend port)
  secure: false, changeOrigin: true
  ```
- **Modify**: `angular.json` → `serve.options.proxyConfig: "proxy.conf.json"`

---

### Step 4: Install Angular Material

- **Action**: Run `ng add @angular/material`
- **Theme**: Select prebuilt theme (e.g., `indigo-pink` or `deeppurple-amber`)
- **Options**: Enable animations, enable global typography

---

### Step 5: Create environment config

- **Target File**: `src/environments/environment.ts`
- **Action**: Create
- **Design**:
  ```
  apiUrl: string          — '/api' (proxied in dev)
  auth0:
    authorizeUri: string  — from backend GET /api/auth/identity-configuration
    clientId: string      — Auth0 client ID
    redirectUri: string   — 'http://localhost:4200/auth/callback'
  ```

- **Target File**: `src/environments/environment.prod.ts`
- **Action**: Create — same shape, production values

---

### Step 6: Create TypeScript models

- **Target Directory**: `src/app/core/models/`
- **Action**: Create files

**`auth.models.ts`**:
```
AuthenticationDto { access_token, refresh_token, id_token, expires_in, token_type, session_id }
IdentityDto { authorizeUri, tokenUri, metadataUri }
SignInRequest { code }
CredentialSignInRequest { email, password }
RegisterCredentialRequest { email, password }
RefreshTokenRequest { refreshToken, sessionId }
LogoutRequest { sessionId }
```

**`expense-report.models.ts`**:
```
ExpenseReportSummaryDto { id, userId, title, status, totalAmount }
ExpenseReportDto { id, userId, title, description, status, totalAmount, items: ExpenseItemDto[] }
ExpenseItemDto { id, amount, currency, category, merchantName, transactionDate }
CreateExpenseReportRequest { title, description? }
UpdateExpenseReportRequest { title, description? }
AddExpenseItemRequest { amount, currency, category, merchantName, transactionDate }
UpdateExpenseItemRequest { amount, currency, category, merchantName, transactionDate }
ReportStatus enum { Draft, Submitted, Approved, Rejected }
```

Note: `AuthenticationDto` property names use `snake_case` (matching backend `[JsonPropertyName]`). Expense report DTOs use `camelCase` (ASP.NET Core default serialization).

---

### Step 7: Create AuthService

- **Target File**: `src/app/core/auth/auth.service.ts`
- **Action**: Create
- **Injectable**: `providedIn: 'root'`
- **Dependencies**: `HttpClient`, `Router`
- **State**:
  - `private _isAuthenticated$ = new BehaviorSubject<boolean>(!!localStorage.getItem('access_token'))`
  - `private _scopes: string[] = []`
- **Public API**:
  ```
  isAuthenticated$: Observable<boolean>
  signIn(email, password): Observable<AuthenticationDto>    — POST /api/auth/credential/signin
  exchangeCode(code): Observable<AuthenticationDto>         — POST /api/auth/signin { code }
  register(email, password): Observable<void>               — POST /api/auth/credential/register
  ssoRedirect(): void                                       — window.location.href = authorizeUri
  fetchScopes(): Observable<string[]>                       — GET /api/auth/scopes
  logout(): Observable<void>                                — POST /api/auth/logout { sessionId }
  hasScope(scope: string): boolean                          — checks _scopes array
  getAccessToken(): string | null                           — localStorage.getItem('access_token')
  getSessionId(): string | null                             — localStorage.getItem('session_id')
  ```
- **Private helpers**:
  ```
  storeTokens(dto: AuthenticationDto): void                 — write to localStorage
  clearTokens(): void                                       — remove from localStorage, emit false
  ```
- **Sign-in flow**: call API → `storeTokens(result)` → `fetchScopes()` → cache in `_scopes` → emit `true`
- **SSO flow**: build Auth0 authorize URL with `response_type=code`, `client_id`, `redirect_uri`, `scope=openid profile email` → `window.location.href`

---

### Step 8: Create HTTP interceptor

- **Target File**: `src/app/core/auth/auth.interceptor.ts`
- **Action**: Create
- **Type**: Functional interceptor (`HttpInterceptorFn` — Angular 18 style)
- **Logic**:
  1. If request URL starts with environment `apiUrl`:
     - Add `Authorization: Bearer <token>` header
     - Add `X-Session-Id: <sessionId>` header
  2. On response, if status 401:
     - Inject `AuthService`, call `clearTokens()`
     - Inject `Router`, navigate to `/login`
- **Register**: In `app.config.ts` via `provideHttpClient(withInterceptors([authInterceptor]))`

---

### Step 9: Create route guards

- **Target File**: `src/app/core/auth/auth.guard.ts`
- **Action**: Create
- **Type**: Functional guard (`CanActivateFn`)
- **Logic**: If `AuthService.isAuthenticated` → allow; else → redirect `/login`

- **Target File**: `src/app/core/auth/scope.guard.ts`
- **Action**: Create
- **Type**: Functional guard (`CanActivateFn`)
- **Logic**: Read `data.scope` from route config → `AuthService.hasScope(scope)` → allow or redirect `/reports`

---

### Step 10: Define app routes

- **Target File**: `src/app/app.routes.ts`
- **Action**: Create
- **Route table**:
  ```
  /login                  → LoginComponent              (no guard)
  /register               → RegisterComponent           (no guard)
  /auth/callback          → CallbackComponent           (no guard)
  /reports                → ReportListComponent          (AuthGuard + ScopeGuard 'expense-reports:read')
  /reports/:id            → ReportDetailComponent        (AuthGuard + ScopeGuard 'expense-reports:read')
  /admin/reports          → AdminReportListComponent     (AuthGuard + ScopeGuard 'expense-reports:read-all')
  /admin/reports/:id      → AdminReportDetailComponent   (AuthGuard + ScopeGuard 'expense-reports:read-all')
  **                      → redirect to /login
  ```
- **Lazy loading**: `expense-reports` and `admin` feature modules loaded lazily via `loadComponent`

---

### Step 11: Create app layout

- **Target File**: `src/app/shared/layout/layout.component.ts`
- **Action**: Create
- **Design**:
  - `MatToolbar` at top: app title "Expense Report", user email (from id_token), logout button
  - `MatSidenav` on left (visible when authenticated):
    - "My Reports" → `/reports` (always visible when authenticated)
    - "Admin" section → `/admin/reports` (visible when `hasScope('expense-reports:read-all')`)
  - `<router-outlet>` for page content
  - Inject `AuthService` to toggle visibility

- **Target File**: `src/app/app.component.ts`
- **Action**: Modify
- **Design**: Wrap with `LayoutComponent` or conditionally show layout based on route (hide for `/login`, `/register`, `/auth/callback`)

---

### Step 12: Build LoginComponent

- **Target File**: `src/app/features/auth/login/login.component.ts`
- **Action**: Create (generate via `ng g c features/auth/login`)
- **Design**:
  - Centered `MatCard` with max-width ~400px
  - Reactive form: `email` (required, email), `password` (required)
  - "Sign In" `MatButton` → calls `AuthService.signIn()`, on success navigate to `/reports`
  - "Sign in with Google" `MatButton` (outlined, with Google icon) → calls `AuthService.ssoRedirect()`
  - Divider with "OR" text between the two options
  - "Don't have an account? Create one" link → navigates to `/register`
  - `MatError` for invalid credentials (catch API error, display message)
  - Loading spinner on the button while request is in progress

---

### Step 13: Build RegisterComponent

- **Target File**: `src/app/features/auth/register/register.component.ts`
- **Action**: Create (generate via `ng g c features/auth/register`)
- **Design**:
  - Centered `MatCard` matching login page style
  - Reactive form: `email` (required, email), `password` (required, min 8, pattern validators), `confirmPassword` (must match)
  - Password validation messages inline:
    - "Must be at least 8 characters"
    - "Must contain an uppercase letter"
    - "Must contain a lowercase letter"
    - "Must contain a digit"
  - "Register" button → `AuthService.register()`, on success navigate `/login` with query param `?registered=true`
  - Login page reads query param and shows "Registration successful. Please sign in." snackbar
  - Error handling: "User not found" → show "Contact your administrator to create your account first."
  - "Back to Login" link

---

### Step 14: Build CallbackComponent

- **Target File**: `src/app/features/auth/callback/callback.component.ts`
- **Action**: Create (generate via `ng g c features/auth/callback`)
- **Design**:
  - On `ngOnInit`: read `code` from `ActivatedRoute.queryParams`
  - If code present → `AuthService.exchangeCode(code)` → on success navigate `/reports` with `replaceUrl: true`
  - If no code or error → navigate `/login` with `replaceUrl: true` and error query param
  - Show a loading spinner while exchanging

---

### Step 15: Create API services

- **Target File**: `src/app/core/api/expense-report.service.ts`
- **Action**: Create
- **Injectable**: `providedIn: 'root'`
- **Methods**:
  ```
  list(status?: string): Observable<ExpenseReportSummaryDto[]>      — GET /api/expense-reports(?status=)
  getById(id: string): Observable<ExpenseReportDto>                  — GET /api/expense-reports/{id}
  create(req: CreateExpenseReportRequest): Observable<{ id: string }>— POST /api/expense-reports
  update(id: string, req: UpdateExpenseReportRequest): Observable<void> — PUT /api/expense-reports/{id}
  delete(id: string): Observable<void>                               — DELETE /api/expense-reports/{id}
  submit(id: string): Observable<void>                               — POST /api/expense-reports/{id}/submit
  reset(id: string): Observable<void>                                — POST /api/expense-reports/{id}/reset
  ```

- **Target File**: `src/app/core/api/expense-item.service.ts`
- **Action**: Create
- **Injectable**: `providedIn: 'root'`
- **Methods**:
  ```
  add(reportId: string, req: AddExpenseItemRequest): Observable<void>
  update(reportId: string, itemId: string, req: UpdateExpenseItemRequest): Observable<void>
  delete(reportId: string, itemId: string): Observable<void>
  ```

- **Target File**: `src/app/core/api/admin.service.ts`
- **Action**: Create
- **Injectable**: `providedIn: 'root'`
- **Methods**:
  ```
  listAll(status?: string): Observable<ExpenseReportSummaryDto[]>
  getById(id: string): Observable<ExpenseReportDto>
  approve(id: string): Observable<void>
  reject(id: string): Observable<void>
  ```

---

### Step 16: Build ReportListComponent

- **Target File**: `src/app/features/expense-reports/report-list/report-list.component.ts`
- **Action**: Create
- **Design**:
  - `MatTable` with columns: Title, Status, Total Amount, Created Date
  - Status column: `MatChip` with color per status (Draft=default, Submitted=primary, Approved=accent, Rejected=warn)
  - `MatSelect` for status filter: All, Draft, Submitted, Approved, Rejected
  - "New Report" `MatFab` or button → opens `ReportFormDialogComponent` in create mode
  - Row click → `router.navigate(['/reports', report.id])`
  - Loading spinner while fetching
  - Empty state: "No expense reports found. Create your first report!"

---

### Step 17: Build ReportDetailComponent

- **Target File**: `src/app/features/expense-reports/report-detail/report-detail.component.ts`
- **Action**: Create
- **Design**:
  - Header section: Title, Status chip, Total Amount, Description, Created/Updated dates
  - Action buttons (conditionally visible):
    - "Edit Report" (Draft only) → opens `ReportFormDialogComponent` in edit mode
    - "Delete Report" (Draft only) → confirmation dialog → `ExpenseReportService.delete()`
    - "Submit Report" (Draft + has items) → confirmation dialog → `ExpenseReportService.submit()`
    - "Reset to Draft" (Rejected only) → confirmation dialog → `ExpenseReportService.reset()`
  - Items section:
    - `MatTable` with columns: Category, Merchant, Amount, Currency, Transaction Date, Actions
    - "Add Item" button (Draft only) → opens `ItemFormDialogComponent`
    - Edit/Delete icon buttons per row (Draft only)
  - Back button → navigate to `/reports`

---

### Step 18: Build ReportFormDialogComponent

- **Target File**: `src/app/features/expense-reports/report-form/report-form-dialog.component.ts`
- **Action**: Create
- **Design**:
  - `MatDialogRef` injection, `@Inject(MAT_DIALOG_DATA)` for optional existing report
  - Title: "Create Report" or "Edit Report"
  - Reactive form: `title` (required, maxLength 100), `description` (optional, textarea)
  - "Cancel" and "Save" buttons
  - On save: call `create()` or `update()` → close dialog with `true` result
  - Parent component listens to `afterClosed()` → refresh list if result is truthy

---

### Step 19: Build ItemFormDialogComponent

- **Target File**: `src/app/features/expense-reports/item-form/item-form-dialog.component.ts`
- **Action**: Create
- **Design**:
  - `@Inject(MAT_DIALOG_DATA)` for `{ reportId: string, item?: ExpenseItemDto }`
  - Title: "Add Expense Item" or "Edit Expense Item"
  - Reactive form:
    - `amount` (required, min 0.01, number input)
    - `currency` (required, `MatSelect` with common currencies: USD, EUR, GBP, VND, THB)
    - `category` (required, `MatSelect` with: Travel, Meals, Lodging, Transport, Supplies, Other)
    - `merchantName` (required, text input)
    - `transactionDate` (required, `MatDatepicker`)
  - On save: call `add()` or `update()` → close dialog with `true`

---

### Step 20: Build AdminReportListComponent

- **Target File**: `src/app/features/admin/admin-report-list/admin-report-list.component.ts`
- **Action**: Create
- **Design**:
  - Similar to `ReportListComponent` but uses `AdminService.listAll()`
  - Additional column: "Owner" (from userId — display as ID or email if available)
  - Default status filter: "Submitted" (pre-selected on load)
  - Row click → navigate to `/admin/reports/{id}`
  - No "New Report" button (admins don't create reports here)

---

### Step 21: Build AdminReportDetailComponent

- **Target File**: `src/app/features/admin/admin-report-detail/admin-report-detail.component.ts`
- **Action**: Create
- **Design**:
  - Same layout as `ReportDetailComponent` but **read-only** (no edit/delete/add item buttons)
  - Action buttons (visible only when status is `Submitted`):
    - "Approve" (green) → confirmation dialog → `AdminService.approve(id)` → refresh
    - "Reject" (red) → confirmation dialog → `AdminService.reject(id)` → refresh
  - After action, status chip updates to reflect new state
  - Back button → navigate to `/admin/reports`

---

### Step 22: Add global error handling

- **Target File**: `src/app/core/error/error.interceptor.ts`
- **Action**: Create
- **Design**:
  - Functional interceptor registered after `authInterceptor`
  - On HTTP error (non-401):
    - Extract error message from `ProblemDetails` response body (`error.error.detail` or `error.error.title`)
    - Show `MatSnackBar` with the message (duration: 5000ms)
  - On 401: skip (handled by auth interceptor)

- **Target File**: `src/app/shared/components/loading-spinner/loading-spinner.component.ts`
- **Action**: Create
- **Design**: Simple `MatProgressSpinner` wrapper, used with `*ngIf="loading"` in page components

---

## 4. File Summary

| # | File | Action |
|---|------|--------|
| 1 | Project scaffold (`ng new`) | Create |
| 2 | `.prettierrc`, `.prettierignore` | Create |
| 3 | `.eslintrc.json` | Modify |
| 4 | `proxy.conf.json` | Create |
| 5 | `angular.json` | Modify (proxy) |
| 6 | Angular Material (`ng add`) | Install |
| 7 | `src/environments/environment.ts` | Create |
| 8 | `src/environments/environment.prod.ts` | Create |
| 9 | `src/app/core/models/auth.models.ts` | Create |
| 10 | `src/app/core/models/expense-report.models.ts` | Create |
| 11 | `src/app/core/auth/auth.service.ts` | Create |
| 12 | `src/app/core/auth/auth.interceptor.ts` | Create |
| 13 | `src/app/core/auth/auth.guard.ts` | Create |
| 14 | `src/app/core/auth/scope.guard.ts` | Create |
| 15 | `src/app/app.routes.ts` | Create |
| 16 | `src/app/app.config.ts` | Modify |
| 17 | `src/app/shared/layout/layout.component.ts` | Create |
| 18 | `src/app/app.component.ts` | Modify |
| 19 | `src/app/features/auth/login/login.component.ts` | Create |
| 20 | `src/app/features/auth/register/register.component.ts` | Create |
| 21 | `src/app/features/auth/callback/callback.component.ts` | Create |
| 22 | `src/app/core/api/expense-report.service.ts` | Create |
| 23 | `src/app/core/api/expense-item.service.ts` | Create |
| 24 | `src/app/core/api/admin.service.ts` | Create |
| 25 | `src/app/features/expense-reports/report-list/report-list.component.ts` | Create |
| 26 | `src/app/features/expense-reports/report-detail/report-detail.component.ts` | Create |
| 27 | `src/app/features/expense-reports/report-form/report-form-dialog.component.ts` | Create |
| 28 | `src/app/features/expense-reports/item-form/item-form-dialog.component.ts` | Create |
| 29 | `src/app/features/admin/admin-report-list/admin-report-list.component.ts` | Create |
| 30 | `src/app/features/admin/admin-report-detail/admin-report-detail.component.ts` | Create |
| 31 | `src/app/core/error/error.interceptor.ts` | Create |
| 32 | `src/app/shared/components/loading-spinner/loading-spinner.component.ts` | Create |

**Total**: ~30 new files/components, 4 modified files.

---

## 5. Security & Edge Cases

| Concern | Handling |
|---------|----------|
| **Token storage** | `localStorage` — acceptable for assessment. Production: `httpOnly` cookies. |
| **401 response** | Auth interceptor clears tokens, redirects to `/login`. Prevents infinite loops by skipping redirect for auth endpoints. |
| **SSO callback code exposure** | `replaceUrl: true` on navigation removes code from browser history. |
| **Scope-based UI** | Navigation items and action buttons are hidden/shown based on `AuthService.hasScope()`. Guards prevent direct URL access. |
| **CORS** | Backend already allows all origins. No changes needed. |
| **Snake_case vs camelCase** | Auth DTOs use `snake_case` (matching `[JsonPropertyName]`). Expense DTOs use `camelCase` (default ASP.NET serialization). TypeScript interfaces must match exactly. |
| **DateOnly serialization** | Backend uses `DateOnly` for `TransactionDate`. Serialized as `"2026-03-25"` string. Angular date picker produces `Date` — convert to `YYYY-MM-DD` string before sending. |

---

When ready to generate code, tell me: **"Execute Step 1"**.
