# Authorization Module — Entity Relationship

## Overview

The `Authorization` module manages identity, roles, and fine-grained permissions using a three-layer model: **Users** hold **Roles**, and **Roles** grant access to **Functions** (identified by a scope string). This design decouples what a user *is* (role) from what they *can do* (scope/function).

---

## Entity Descriptions

### `User`

Represents an authenticated person in the system.

| Field | Type | Purpose |
| --- | --- | --- |
| `Id` | `Guid` | Primary key — internal identifier used across all modules |
| `FirstName` | `string` | Display name (first) |
| `LastName` | `string` | Display name (last) |
| `Email` | `string` | Unique login identifier; used to match JWT `email` claim |
| `UserRoles` | navigation | Roles assigned to this user (via `UserRole` join) |
| `CreatedAt` | `DateTime` | Audit — when the user was created |
| `CreatedBy` | `string?` | Audit — who created the user |
| `UpdatedAt` | `DateTime?` | Audit — last modification timestamp |
| `UpdatedBy` | `string?` | Audit — who last modified the user |
| `IsDeleted` | `bool` | Soft-delete flag inherited from `AuditEntity<T>` |

**Purpose**: the central identity record. Every expense report is linked to a user's `Id`. Created manually via `POST /api/users` after the first Auth0 login.

---

### `Role`

A named permission group (e.g. `user`, `admin`).

| Field | Type | Purpose |
| --- | --- | --- |
| `Id` | `Guid` | Primary key |
| `Name` | `string` | Human-readable role name (`user` / `admin`) |
| `UserRoles` | navigation | Users who hold this role (via `UserRole` join) |
| `RoleFunctions` | navigation | Scopes granted to this role (via `RoleFunction` join) |
| Audit fields | — | `CreatedAt`, `UpdatedAt`, `IsDeleted` inherited from `AuditEntity<T>` |

**Purpose**: groups a set of allowed operations. A user can hold multiple roles; a role can be assigned to many users.

---

### `Function`

A named operation identified by a scope string (e.g. `expense-reports:create`).

| Field | Type | Purpose |
| --- | --- | --- |
| `Scope` | `string` | **Primary key** — the scope string that identifies the operation |
| `RoleFunctions` | navigation | Roles that have been granted this function |

**Purpose**: the atomic unit of permission. Each API endpoint requires exactly one `Function.Scope`. Functions are static — they are seeded at startup and never changed at runtime.

---

### `UserRole` *(join table)*

Maps a `User` to a `Role` (many-to-many).

| Field | Type | Purpose |
| --- | --- | --- |
| `UserId` | `Guid` (FK) | References `User.Id` |
| `RoleId` | `Guid` (FK) | References `Role.Id` |
| `User` | navigation | The assigned user |
| `Role` | navigation | The assigned role |

**Composite PK**: `(UserId, RoleId)`

**Purpose**: a user can have multiple roles, and a role can be assigned to multiple users. Assigning a role to a user transitively grants all the role's functions/scopes.

---

### `RoleFunction` *(join table)*

Maps a `Role` to a `Function` scope (many-to-many).

| Field | Type | Purpose |
| --- | --- | --- |
| `RoleId` | `Guid` (FK) | References `Role.Id` |
| `Scope` | `string` (FK) | References `Function.Scope` |
| `Role` | navigation | The owning role |
| `Function` | navigation | The granted function |

**Composite PK**: `(RoleId, Scope)`

**Purpose**: defines which operations a role is permitted to perform. Changing a role's functions immediately affects all users who hold that role.

---

## Entity Relationship Diagram

```mermaid
erDiagram
    User {
        Guid Id PK
        string FirstName
        string LastName
        string Email
        DateTime CreatedAt
        string CreatedBy
        DateTime UpdatedAt
        string UpdatedBy
        bool IsDeleted
    }

    Role {
        Guid Id PK
        string Name
        DateTime CreatedAt
        string CreatedBy
        DateTime UpdatedAt
        string UpdatedBy
        bool IsDeleted
    }

    Function {
        string Scope PK
    }

    UserRole {
        Guid UserId FK
        Guid RoleId FK
    }

    RoleFunction {
        Guid RoleId FK
        string Scope FK
    }

    User ||--o{ UserRole : "assigned to"
    Role ||--o{ UserRole : "held by"
    Role ||--o{ RoleFunction : "grants"
    Function ||--o{ RoleFunction : "granted to"
```

---

## Permission Resolution Flow

```mermaid
flowchart LR
    U[User] -->|has many| UR[UserRole]
    UR -->|references| R[Role]
    R -->|has many| RF[RoleFunction]
    RF -->|references| F[Function / Scope]
    F -->|checked by| API[API Endpoint Policy]
```

A user's effective permissions are resolved as:

```
User → UserRole[] → Role[] → RoleFunction[] → Function.Scope[]
```

The `/api/auth/scopes` endpoint returns this resolved list to the client. Auth0 Actions inject the same list into the JWT `scope` claim for server-side policy checks.

---

## Seeded Data (startup)

| Entity | Row | Notes |
| --- | --- | --- |
| `Role` | `user` | Regular employee — expense report CRUD + submit + reset |
| `Role` | `admin` | Manager — list all reports, approve, reject |
| `Function` | `expense-reports:create` | User scope |
| `Function` | `expense-reports:read` | User scope |
| `Function` | `expense-reports:update` | User scope |
| `Function` | `expense-reports:delete` | User scope |
| `Function` | `expense-reports:submit` | User scope (DRAFT → SUBMITTED) |
| `Function` | `expense-reports:reset` | User scope (REJECTED → DRAFT) |
| `Function` | `expense-items:create` | User scope |
| `Function` | `expense-items:update` | User scope |
| `Function` | `expense-items:delete` | User scope |
| `Function` | `expense-reports:read-all` | Admin scope |
| `Function` | `expense-reports:approve` | Admin scope (SUBMITTED → APPROVED) |
| `Function` | `expense-reports:reject` | Admin scope (SUBMITTED → REJECTED) |
