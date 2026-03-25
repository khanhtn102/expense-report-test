---
description: API layer conventions — Carter endpoints, authentication, RBAC, response shapes
paths:
  - "expense-report/Modules/**/APIs/**/*.cs"
---

# API Rules

## Carter Endpoints

- All endpoint classes implement `ICarterModule` and register routes in `AddRoutes(IEndpointRouteBuilder app)`.
- Group routes under a common prefix: `/api/expense-reports`, `/api/expense-items`, `/api/admin`, etc.
- Return `IResult` — use `Results.Ok()`, `Results.Created()`, `Results.NoContent()`, `Results.NotFound()`.

## Authentication

- All endpoints except `/api/auth/signin`, `/api/auth/refresh-token`, and `/health` require `RequireAuthorization()`.
- Requests must include `Authorization: Bearer <token>` and `X-Session-Id: <id>` headers.
- Session validation is enforced by `SessionValidationMiddleware` — no need to replicate in endpoint handlers.

## RBAC

| Endpoint Group | Required Role |
|---|---|
| `POST /api/auth/**` | Anonymous |
| `GET/POST/PUT/DELETE /api/expense-reports/**` | `user` |
| `GET/POST/PUT/DELETE /api/expense-items/**` | `user` |
| `GET/POST /api/admin/**` | `admin` |

- Apply role policies via `.RequireAuthorization(policy => policy.RequireRole("user"))` or `"admin"`.
- Ownership enforcement (a user can only access their own reports) must be validated in the command/query handler, not in the endpoint.

## Response Conventions

- Return the created/updated resource DTO on `201 Created` and `200 OK` mutations.
- Use `ProblemDetails` format for errors — handled globally via exception middleware, not per-endpoint try/catch.
- List endpoints return an array (or paginated wrapper if added later) — never return `null` for collections.
