You will build a REST API for a lightweight Expense Report Management System. The scope is intentionally limited to fit a single working day. Resist the urge to over-build.

---

## 01 · Domain Model

Implement the following core entities and their relationships:

| Entity | Key Fields | Notes |
|---|---|---|
| `User` | id, email, password_hash, role | Roles: `user` \| `admin` |
| `Expense Report` | id, user_id (FK), title, description, status, total_amount (computed) | See state machine below |
| `Expense Item` | id, report_id (FK), amount, currency, category, merchant_name, transaction_date | Cascade delete with Report |

### 1.1 Status State Machine

The `status` field must follow this lifecycle. Validate transitions at the **service layer** — not in controllers.

```
  User actions                              Admin actions
  ─────────────────────────────────────────────────────────

  DRAFT  ──[Submit]──►  SUBMITTED  ──[Approve]──►  APPROVED
    ▲                       │                         (final)
    │                       │ [Reject]
    └───────────────────────┘
                        REJECTED  (user may re-edit & re-submit)
```

- **`DRAFT`** — user can add / edit / delete items.
- **`SUBMITTED`** — report is locked; no item edits allowed.
- **`APPROVED`** — terminal state set by admin.
- **`REJECTED`** — set by admin. User regains edit rights and can re-submit.

> Your choice for `REJECTED → re-submit` (back to `DRAFT` or directly to `SUBMITTED`) is yours to make — document it in `DECISIONS.md`.

---

## 02 · Functional Requirements

### 2.1 Authentication & Authorization

- JWT-based signup / login.
- RBAC: `user` and `admin` roles with appropriate access controls.
- Protect all endpoints accordingly.

### 2.2 Expense Reports (User)

- CRUD on own reports — delete only allowed in `DRAFT` state.
- Submit a report (`DRAFT` → `SUBMITTED`).
- List own reports, filterable by status.

### 2.3 Expense Items

- CRUD on items — only allowed when the parent report is in `DRAFT`.
- `total_amount` on the report must reflect the sum of its items (computed).

### 2.4 Admin Endpoints

- List all reports across all users, filterable by status.
- Approve or reject a `SUBMITTED` report.