# Analysis: UI Application

## 1. Feature Overview

Build an Angular 18 frontend that consumes the expense-report API. The app provides two authentication methods (credential-based login and SSO via Auth0/Google), role-based views (user vs admin), and full expense report lifecycle management.

**Why**: The backend assessment is feature-complete but has no user-facing interface. A frontend validates the API design end-to-end and demonstrates full-stack capability.

## 2. Scope Boundaries

### INCLUDED

- Angular 18 application scaffolded with Angular CLI.
- ESLint + Prettier setup for formatting and linting.
- Angular Material as the default theme (Angular's provided component library).
- Login page with two options:
  - Username/password form → `POST /api/auth/credential/signin`
  - SSO via Google button → Auth0 authorization code flow (redirects to Auth0 authorize URL with Google social connection)
- Register account page (linked from login page) → `POST /api/auth/credential/register`
- Auth token + session management:
  - Store `access_token`, `id_token`, `session_id` after login.
  - Attach `Authorization: Bearer <token>` and `X-Session-Id: <id>` headers to all API calls.
  - Token refresh via `POST /api/auth/refresh-token` (SSO flow only).
  - Logout → `POST /api/auth/logout`.
- Route guards based on user scopes:
  - **User guard**: allows access to expense report CRUD pages if user has `expense-reports:*` scopes.
  - **Admin guard**: allows access to admin pages if user has `expense-reports:read-all`, `expense-reports:approve`, `expense-reports:reject` scopes.
- User features:
  - List own expense reports (with status filter) → `GET /api/expense-reports?status=`
  - View expense report detail with items → `GET /api/expense-reports/{id}`
  - Create expense report → `POST /api/expense-reports`
  - Update expense report → `PUT /api/expense-reports/{id}`
  - Delete expense report → `DELETE /api/expense-reports/{id}`
  - Submit expense report → `POST /api/expense-reports/{id}/submit`
  - Reset rejected report to draft → `POST /api/expense-reports/{id}/reset`
  - Add expense item → `POST /api/expense-reports/{reportId}/items`
  - Update expense item → `PUT /api/expense-reports/{reportId}/items/{itemId}`
  - Delete expense item → `DELETE /api/expense-reports/{reportId}/items/{itemId}`
- Admin features:
  - List all submitted expense reports → `GET /api/admin/expense-reports?status=`
  - View any expense report detail → `GET /api/admin/expense-reports/{id}`
  - Approve expense report → `POST /api/admin/expense-reports/{id}/approve`
  - Reject expense report → `POST /api/admin/expense-reports/{id}/reject`

### EXCLUDED

- User management UI (create/update users, assign roles) — admin-only backend operation.
- Self-registration that creates a new `User` record — the backend `POST /api/users` requires auth. The register page only creates credentials for an **existing** user (created by admin). The register page will note this.
- Password reset / forgot password flow.
- Mobile-responsive design (desktop-first, basic responsiveness from Angular Material).
- Unit tests or E2E tests for the Angular app (can be added later).
- Internationalization (i18n).
- Dark mode / theme switching.
- Real-time notifications (WebSocket/SignalR).

## 3. High-Level Flow Diagrams

### Authentication Flow

```mermaid
flowchart TD
    A[Login Page] --> B{User choice}
    B -->|Username/Password| C[POST /api/auth/credential/signin]
    B -->|SSO via Google| D[Redirect to Auth0 authorize URL]
    D --> E[Auth0 login with Google]
    E --> F[Callback with authorization code]
    F --> G[POST /api/auth/signin with code]
    C --> H[Receive AuthenticationDto]
    G --> H
    H --> I[Store tokens + sessionId in localStorage]
    I --> J[Fetch scopes: GET /api/auth/scopes]
    J --> K[Store scopes in memory]
    K --> L{Has admin scopes?}
    L -->|Yes| M[Redirect to Admin Dashboard]
    L -->|No| N[Redirect to User Dashboard]

    A --> O[Click 'Create Account']
    O --> P[Register Page]
    P --> Q[POST /api/auth/credential/register]
    Q --> R[Success → Redirect to Login]
```

### Expense Report Lifecycle (User View)

```mermaid
stateDiagram-v2
    [*] --> Draft: Create Report
    Draft --> Draft: Add/Edit/Remove Items
    Draft --> Submitted: Submit
    Submitted --> Approved: Admin Approves
    Submitted --> Rejected: Admin Rejects
    Rejected --> Draft: Reset to Draft
    Approved --> [*]
```

### Request Interceptor Flow

```mermaid
sequenceDiagram
    participant Component
    participant Interceptor as HTTP Interceptor
    participant API as Backend API

    Component->>Interceptor: HTTP Request
    Interceptor->>Interceptor: Attach Bearer token header
    Interceptor->>Interceptor: Attach X-Session-Id header
    Interceptor->>API: Modified Request
    API-->>Interceptor: Response
    alt 401 Unauthorized
        Interceptor->>Interceptor: Clear tokens
        Interceptor->>Component: Redirect to login
    end
    Interceptor-->>Component: Response
```

## 4. Key Technical Changes

### Angular Application Structure

```
expense-report-ui/
├── src/
│   ├── app/
│   │   ├── core/                          # Singleton services, guards, interceptors
│   │   │   ├── auth/
│   │   │   │   ├── auth.service.ts        # Login, logout, token storage, SSO redirect
│   │   │   │   ├── auth.guard.ts          # Route guard checking authentication
│   │   │   │   ├── scope.guard.ts         # Route guard checking specific scopes
│   │   │   │   └── auth.interceptor.ts    # HTTP interceptor for token + session headers
│   │   │   ├── api/
│   │   │   │   ├── expense-report.service.ts
│   │   │   │   ├── expense-item.service.ts
│   │   │   │   └── admin.service.ts
│   │   │   └── models/                    # TypeScript interfaces matching backend DTOs
│   │   ├── features/
│   │   │   ├── auth/
│   │   │   │   ├── login/                 # Login page component
│   │   │   │   ├── register/              # Register page component
│   │   │   │   └── callback/              # SSO callback component
│   │   │   ├── expense-reports/
│   │   │   │   ├── report-list/           # List with status filter
│   │   │   │   ├── report-detail/         # Detail view with items
│   │   │   │   ├── report-form/           # Create/edit report dialog
│   │   │   │   └── item-form/             # Add/edit expense item dialog
│   │   │   └── admin/
│   │   │       ├── admin-report-list/     # All submitted reports
│   │   │       └── admin-report-detail/   # Review + approve/reject
│   │   ├── shared/                        # Shared components (layout, nav, etc.)
│   │   └── app.routes.ts                  # Route definitions with guards
│   └── environments/
│       ├── environment.ts                 # API base URL, Auth0 config
│       └── environment.prod.ts
```

### Backend API Mapping

| UI Feature | API Endpoint | Scope Required |
|------------|-------------|----------------|
| Credential login | `POST /api/auth/credential/signin` | None |
| SSO login | Redirect → Auth0 → `POST /api/auth/signin` | None |
| Register | `POST /api/auth/credential/register` | None |
| Get scopes | `GET /api/auth/scopes` | Authenticated |
| Logout | `POST /api/auth/logout` | Authenticated |
| List reports | `GET /api/expense-reports` | `expense-reports:read` |
| View report | `GET /api/expense-reports/{id}` | `expense-reports:read` |
| Create report | `POST /api/expense-reports` | `expense-reports:create` |
| Update report | `PUT /api/expense-reports/{id}` | `expense-reports:update` |
| Delete report | `DELETE /api/expense-reports/{id}` | `expense-reports:delete` |
| Submit report | `POST /api/expense-reports/{id}/submit` | `expense-reports:submit` |
| Reset report | `POST /api/expense-reports/{id}/reset` | `expense-reports:reset` |
| Add item | `POST /api/expense-reports/{reportId}/items` | `expense-items:create` |
| Update item | `PUT /api/expense-reports/{reportId}/items/{itemId}` | `expense-items:update` |
| Delete item | `DELETE /api/expense-reports/{reportId}/items/{itemId}` | `expense-items:delete` |
| Admin: list all | `GET /api/admin/expense-reports` | `expense-reports:read-all` |
| Admin: view | `GET /api/admin/expense-reports/{id}` | `expense-reports:read-all` |
| Admin: approve | `POST /api/admin/expense-reports/{id}/approve` | `expense-reports:approve` |
| Admin: reject | `POST /api/admin/expense-reports/{id}/reject` | `expense-reports:reject` |

## 5. Design & Risk Considerations

### Security

- **Token storage**: `localStorage` for tokens and sessionId. Acceptable for this assessment. Production would use `httpOnly` cookies or in-memory storage.
- **HTTP interceptor**: Must attach both `Authorization` and `X-Session-Id` headers. On 401, clear stored tokens and redirect to login.
- **SSO callback**: The callback page receives the authorization code as a query parameter. It must exchange it immediately via `POST /api/auth/signin` and never expose the code in browser history (use `replaceUrl` navigation).

### Edge Cases

| Edge Case | Mitigation |
|-----------|------------|
| User has both admin and user scopes | Show a navigation menu with both sections. Default landing page based on primary role. |
| Token expires mid-session | HTTP interceptor catches 401, clears session, redirects to login with a "Session expired" message. |
| Register with email not in system | Backend returns 400 "User not found". UI shows clear error: "Please contact your administrator to create your account first." |
| SSO callback with invalid/expired code | `POST /api/auth/signin` fails. Redirect to login with error message. |
| Browser back button after logout | Auth guard checks token existence, redirects to login. |

### Performance

- Lazy-load feature modules (`expense-reports`, `admin`) to keep initial bundle small.
- Login and register pages are eagerly loaded (small, needed immediately).

## 6. Implementation Strategy

### Phase 1: Project Setup & Auth Infrastructure

- Scaffold Angular 18 app with Angular CLI.
- Install and configure Angular Material.
- Set up ESLint + Prettier.
- Create core services: `AuthService`, HTTP interceptor, route guards.
- Create environment config with API URL and Auth0 settings.

### Phase 2: Authentication Pages

- Login page with credential form and SSO button.
- Register page with email/password form.
- SSO callback page.
- Layout with navigation (sidebar or top nav).

### Phase 3: User Features — Expense Reports

- Report list page with status filter.
- Report detail page with expense items.
- Create/edit report dialog.
- Add/edit/delete expense items.
- Submit and reset actions.

### Phase 4: Admin Features

- Admin report list (all submitted reports).
- Admin report detail with approve/reject actions.
- Scope-based navigation visibility.

### Phase 5: Polish

- Error handling (toast notifications for API errors).
- Loading states (spinners, skeleton screens).
- Form validation messages.
