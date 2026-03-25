# Architecture Decision Records

## ADR-001: Modular Monolith over a Lightweight CRUD Service

**Date**: 2026-03-20
**Status**: Accepted

### ADR-001 Context

The requirement is a take-home assessment scoped to a small expense-report domain. The simplest viable delivery would be a flat, script-style service — a single project, a plain `DbContext`, and thin controller endpoints with no layering.

The alternative was to treat the assessment as a real production application and apply Clean Architecture, DDD, and a modular monolith structure — exactly as I would for a greenfield system intended to grow.

### ADR-001 Decision

**Modular monolith with Clean Architecture and DDD** was chosen over a lightweight single-project implementation.

### ADR-001 Rationale

#### Building a Real Application, Not a Passing Answer

The goal of the assessment is to demonstrate how I design and build software, not merely to satisfy the listed requirements in the minimum number of lines. A flat CRUD service would pass the functional tests but reveal nothing about architectural thinking, domain modelling, or maintainability instincts. A modular monolith shows what I would actually ship.

#### Clean Architecture — Maintainability Over Convenience

Clean Architecture enforces strict layer boundaries (Domain → Application → Infrastructure → API). This means:

- Business rules live in domain models, not in controllers or EF queries. A rule change touches one place.
- The infrastructure (SQL Server, EF Core, MassTransit) is a detail — it can be swapped without touching business logic.
- Dependencies point inward only. No layer reaches past its neighbour.

A flat service collapses these boundaries immediately. What starts as a 300-line project becomes unmaintainable at 3 000 lines because everything depends on everything.

#### DDD — Focus on Business, Not Functions

Domain-Driven Design pushes the question from *"what functions do I need?"* to *"what does the domain actually do?"*. The result is:

- Aggregate roots (`ExpenseReport`) own their invariants. The state machine lives on the aggregate, not in a service method. Invalid transitions throw `BusinessException` at the domain level, not at the HTTP level.
- The ubiquitous language (Submit, Approve, Reject, ResetToDraft) maps directly to CQRS commands. Reading the command list describes the business, not the database.
- New features extend the domain model first; persistence and API surface follow.

A function-oriented design produces a `ReportService` with `SubmitReport(id)` that mixes database access, business validation, and status update in one method — difficult to test, reason about, or extend.

#### Modular Monolith — Right Size for the Timeline, Domain, and Deployment

Architectural style should match the actual constraints of the project, not a hypothetical future scale. Three factors made a modular monolith the correct choice here:

- **Timeline**: The scope is bounded and the delivery window is short. A microservices split would consume that time on infrastructure (container orchestration, inter-service auth, distributed tracing) rather than on domain logic. A monolith ships faster without sacrificing internal structure.
- **Domain scope**: The business domain is small and cohesive — two bounded contexts (`Authorization`, `ExpenseReport`) with well-understood relationships. Microservices are justified when teams, domains, and deployment lifecycles diverge independently. At this size, the communication overhead between services exceeds the organisational benefit.
- **Single deployment unit**: One binary, one database, one `dotnet run`. No service mesh, no container registry, no orchestration layer. This reduces operational burden to near-zero while the architecture still keeps modules isolated enough to extract into services later if the domain grows.

Splitting into microservices at this scale would introduce distributed system overhead (network latency, eventual consistency, service discovery) with no benefit. A modular monolith gives:

- Each domain (`Authorization`, `ExpenseReport`) is a self-contained module with its own `DbContext`, schema, migrations, and handlers.
- Modules communicate via MediatR within the process and MassTransit events for async cross-module integration — the same contracts a future microservice split would use.
- The deployment unit is a single binary. Operational complexity stays low while the internal architecture stays clean.

### ADR-001 Consequences

- More initial boilerplate than a flat service (module registration, `InfrastructureRegistration`, design-time factories, etc.).
- Steeper onboarding curve for developers unfamiliar with CQRS or DDD.
- The architecture pays off as the domain grows: adding a new module follows the same pattern and does not touch existing modules.

---

## ADR-002: SSO via Auth0 over Self-Managed Credentials

**Date**: 2026-03-20
**Status**: Accepted

### ADR-002 Context

The system needs to authenticate users. The two primary options were:

1. **Self-managed credentials** — store a hashed password per user in the `authorization` schema, implement signup/login/reset flows in-house.
2. **SSO via a trusted identity provider (Auth0)** — delegate all credential management to Auth0; the application only handles the OAuth 2.0 authorization code exchange.

### ADR-002 Decision

**SSO via Auth0** was chosen. The application never stores, touches, or transmits user passwords. Auth0 is the single source of truth for identity.

### ADR-002 Rationale

#### Security

- Storing passwords — even properly hashed with bcrypt/Argon2 — creates a high-value target. A DB breach exposes a crackable hash corpus. Delegating to Auth0 removes this attack surface entirely from our codebase and infrastructure.
- Password reset, account lockout, brute-force protection, and breached-credential detection are handled by Auth0 and battle-tested at scale. Implementing these correctly in-house is non-trivial and easy to get wrong.
- Even a well-intentioned developer pushing a bug to the credential-handling code can introduce a vulnerability (timing attacks, hash truncation, unsafe comparison). With SSO, that code simply does not exist in our repo.

#### Feature Velocity

- Multi-factor authentication (MFA/2FA), passkeys, social login (Google, Microsoft), and enterprise SSO (SAML, OIDC federation) are Auth0 features that can be enabled via configuration — no code changes required.
- Building equivalent features in-house would take significant time and ongoing maintenance.

#### Multi-Application Integration

- Auth0 issues a standard JWT that any service can validate independently. Adding a new application (mobile app, internal tool, partner integration) means registering a new Auth0 client — not forking auth code or sharing a password DB.
- Single sign-on across multiple apps is free — users authenticated in one app are already authenticated in all others that trust the same Auth0 tenant.

#### Compliance

- Auth0 is SOC 2 Type II certified and GDPR-compliant. Credential storage and processing obligations fall on Auth0, reducing our own compliance scope.

### ADR-002 Consequences

- The application depends on Auth0 availability for login. Mitigated by Auth0's 99.99% SLA and the use of refresh tokens for session continuity.
- Local development requires a configured Auth0 tenant. A development tenant can be created for free.
- User identity in the system is correlated by email (from the Auth0 JWT `email` claim) rather than a self-issued user ID in the token. Internal user `Guid` IDs are managed in the `authorization` schema and linked to the email at first login.

---

## ADR-003: REJECTED → DRAFT (two-step re-submit)

**Date**: 2026-03-20
**Status**: Accepted

### Context

The requirement leaves open whether a rejected expense report should transition directly back to `SUBMITTED` (one step) or return to `DRAFT` first (two steps) before the user can re-submit.

### Decision

**Option REJECTED → DRAFT → SUBMITTED** was chosen.

The flow requires two explicit user actions:

1. `ResetToDraft` — moves the report from `REJECTED` back to `DRAFT`, re-enabling item edits.
2. `Submit` — moves the report from `DRAFT` to `SUBMITTED` for re-review.

### Rationale

- A report is rejected because something is wrong. Returning to `DRAFT` forces the user to review and correct items before re-submitting, which is the intended purpose of rejection.
- Allows the user to add, edit, or remove expense items between rejection and re-submission.
- Keeps the state machine consistent: `SUBMITTED` is always entered via the single `DRAFT → Submit` edge, with no special shortcut transitions.
- Prevents re-submitting an unchanged report immediately after rejection.

### Consequences

- Requires two API calls instead of one (`POST /expense-reports/{id}/reset` then `POST /expense-reports/{id}/submit`).
- `ResetToDraft` is a user-only action; admins cannot trigger it.

---

## ADR-004: IMemoryCache for Sessions and Outbox — Known Scale-Out Limitation

> **If I had more days**, I would implement Redis as a distributed cache and add a distributed lock around the outbox processor. The sections below explain exactly what is missing and how it would be addressed.

**Date**: 2026-03-20
**Status**: Accepted (with known trade-off)

### ADR-004 Context

The current implementation uses two in-process mechanisms:

1. **`IMemoryCache` for session storage** — `SingInCommandHandler` writes `SessionId → value` into the local in-memory cache. `SessionValidationMiddleware` reads from the same cache to validate every authenticated request.
2. **Quartz + in-process outbox processor** — `ProcessOutboxMessageJob<TContext>` runs every 10 seconds inside the application process, reads unprocessed `OutboxMessage` rows, publishes them via MassTransit, and marks them as processed. There is currently no distributed lock — any running instance can pick up the same message.

Both work correctly for a single-instance deployment but break under horizontal scale-out.

### ADR-004 Decision

**`IMemoryCache` and the current single-instance outbox processor are accepted for now**, given the assessment timeline. A Redis-backed solution is the intended next step when time permits.

### ADR-004 Rationale

#### Why `IMemoryCache` Cannot Scale Out

`IMemoryCache` is process-local. If the API is deployed as two or more instances behind a load balancer:

- Instance A issues a session and stores `SessionId → value` in its own memory.
- Instance B receives the next request from the same user. `SessionValidationMiddleware` checks its own cache — the key does not exist — and returns `401 Unauthorized`.
- The user is effectively logged out on every request that hits a different instance.

**Intended fix**: replace `IMemoryCache` with `IDistributedCache` backed by **Redis**. The session key/value is written to Redis on sign-in and read from Redis on every request. All instances share the same cache, so session validation is consistent regardless of which instance handles the request.

#### Why the Outbox Processor Cannot Scale Out

`ProcessOutboxMessageJob<TContext>` reads unprocessed `OutboxMessage` rows with no concurrency control:

```text
Instance A: SELECT * FROM OutboxMessage WHERE ProcessedOnUtc IS NULL  → [msg-1, msg-2]
Instance B: SELECT * FROM OutboxMessage WHERE ProcessedOnUtc IS NULL  → [msg-1, msg-2]  (same rows)
Instance A: publishes msg-1 → marks processed
Instance B: publishes msg-1 → publishes duplicate → marks processed
```

Both instances pick up the same messages, publish them twice to Azure Service Bus, and mark them as processed. Consumers receive duplicate events — a correctness violation.

**Intended fix**: wrap the outbox fetch-and-publish cycle in a **distributed lock** using Redis (`StackExchange.Redis` + `RedLock.net` or the `IDistributedLock` abstraction). Before fetching messages, an instance acquires an exclusive lock with a short TTL (e.g., 15 seconds). Only the lock holder processes messages; other instances skip the cycle. The lock is released after all messages are published and marked processed.

```text
Instance A: ACQUIRE LOCK "outbox-processor" (TTL=15s) → success
Instance B: ACQUIRE LOCK "outbox-processor" → fail → skip this cycle
Instance A: fetch → publish → mark processed → RELEASE LOCK
```

This guarantees at-most-once publishing per outbox job cycle, and the natural at-least-once guarantee of MassTransit + Azure Service Bus handles any edge cases where the lock expires before the cycle completes.

### ADR-004 Consequences

**Current (single-instance only):**

- Session validation works correctly.
- Outbox messages are published exactly once per cycle.
- Deploying more than one instance causes session inconsistency and duplicate event publishing.

**With Redis (multi-instance ready):**

- Replace `services.AddMemoryCache()` with `services.AddStackExchangeRedisCache(...)` and update `SingInCommandHandler` + `SessionValidationMiddleware` to use `IDistributedCache`.
- Add a distributed lock provider (e.g., `RedLock.net`) and wrap `ProcessOutboxMessageJob<TContext>.Execute` in a lock acquire/release.
- Add Redis to `docker-compose.yml` (`redis:7-alpine`, port `6379`).
- No domain logic or API surface changes required — the fix is entirely in the infrastructure layer.
