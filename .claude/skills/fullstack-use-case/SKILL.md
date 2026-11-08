---
name: fullstack-use-case
description: Plan and implement an end-to-end Tickly feature across React UI, API endpoint, CQRS handler, domain behavior, persistence, and tests.
---

# End-to-end Tickly use case

## Goal
Deliver one coherent vertical slice while keeping the frontend and backend contracts synchronized. Avoid implementing only the UI or only the API when the requested behavior requires both.

## Workflow
1. Clarify user-visible behavior and acceptance criteria.
2. Trace whether the backend capability/endpoint already exists. Inspect the endpoint, request/response records, handler, errors, auth policy, and persistence.
3. Inspect the frontend structure and current package setup. Remember that `Tickly.Web` is a bare React/Vite starter and currently has no routing or API layer.
4. Define the API contract from actual C# source; don't guess field names or statuses.
5. Implement backend request/validator/handler/endpoint in the owning capability, following `cqrs-feature`, `result-pattern`, `domain-modeling`, and `efcore-persistence`.
6. Add backend unit tests and architecture tests if relevant.
7. Implement the UI in `Tickly.Web`, following `frontend-react-vite` and `frontend-api-integration`. Keep state, loading, errors, empty state, and accessibility in scope.
8. If schema changes are needed, generate and inspect EF migrations.
9. Verify the complete path: user action → React handler → API client/request → endpoint → CQRS handler/domain → persistence → response → UI state.
10. Run backend tests/build and frontend lint/build as relevant. State any checks not run.

## Cross-stack contract checklist
- HTTP method and `/api/` route prefix.
- Request JSON names, nullability, and enum representation.
- Response DTO shape and date/time format.
- Authentication requirement and how access token is attached.
- Refresh-cookie credentials behavior if applicable.
- Expected error statuses and ProblemDetails shape.
- Ownership/authorization rules enforced on server.
- Pagination, filtering, sorting, and cursor semantics.
- Realtime events only when publishers and payloads are verified.

## Avoid
- Duplicating server business rules only in frontend validation.
- Trusting client-supplied user IDs or role claims.
- Returning internal entity shapes as API contracts.
- Inventing frontend routes, global stores, component kits, or API client conventions before establishing them.
- Silently changing a backend contract to make a frontend implementation easier.
