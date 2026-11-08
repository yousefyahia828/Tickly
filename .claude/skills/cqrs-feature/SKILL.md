---
name: cqrs-feature
description: Add or modify Tickly backend use cases using the repository's nested CQRS feature, validator, handler, and minimal API endpoint conventions.
---

# Implement a CQRS feature in Tickly

## Canonical shape
Use a single file per use case under the capability's `Features/` directory. The feature class is static; its request, validator, handler, and endpoint are nested inside it.

Typical structure:
- `public static class Create`
- `public sealed record Request(...)` for the HTTP input when distinct from the command.
- `internal sealed record Command(...) : ICommand<T>` or `public sealed record Query(...) : IQuery<T>`.
- `internal sealed class Validator : FailFastValidator<Command>` when validation is needed.
- `internal sealed class Handler(...) : ICommandHandler<Command,T>` or `IQueryHandler<Query,T>`.
- `public sealed class Endpoint : IEndpoint`.

Follow the exact nearby feature if its shape differs. Some endpoints use a public request mapped to an internal command; some use a query directly.

## Implementation sequence
1. Identify the owning capability and closest equivalent use case.
2. Read the whole reference feature and any entity methods/errors/configuration it relies on.
3. Define the request/command/query contract with the smallest necessary fields.
4. Put validation in a colocated `Validator` using FluentValidation and project-specific validation helpers.
5. Keep orchestration in the handler. Enforce user ownership and business constraints on the server.
6. Put state transitions/invariants on the domain entity where that matches existing behavior.
7. Add a sealed endpoint implementing `IEndpoint`; map it to a relative route under the global `api/` group.
8. Add response metadata (`Produces`, `ProducesProblem`) consistently with neighboring endpoints.
9. Add unit tests and architecture tests only if structural rules or shared behavior change.

## Endpoint conventions
- Implement `IEndpoint.MapEndpoint(IEndpointRouteBuilder app)`.
- Endpoint discovery and registration are automatic through `AddEndpoints()` and `MapEndpoints(...)`; do not manually register each endpoint.
- The global route group is `api/` in `Program.cs`. Feature endpoint route strings are relative to it (e.g. `todos/{id:guid}`, `auth/login`).
- Use `IUserContext` for authenticated user identity. Never trust a client-supplied user ID for an authenticated action.
- Send request via `ISender.Send(..., cancellationToken)`.
- Map success and expected failure with `Result.Match(...)` / `CustomResults.Problem` or the precise established pattern used by the neighboring feature.
- Apply `.RequireAuthorization(...)` and rate limiting where the use case requires them. Verify policy names and existing endpoint behavior.
- Return correct status codes and response DTOs; do not leak internal entities.

## Example references
- Create todo: `src/Tickly.Api/Todos/Features/Create.cs` (Request -> Command, validator, handler, endpoint).
- Read todo: `src/Tickly.Api/Todos/Features/GetById.cs` (Query, projection, ownership filter, endpoint).
- Login: `src/Tickly.Api/Users/Features/Auth/Login.cs` (auth flow, cookies, rate limit).
- Notifications: `src/Tickly.Api/Notifications/Features/Get.cs` (cursor pagination).

## Common mistakes to avoid
- Do not put commands/queries/handlers/validators in separate generic folders; colocation is enforced.
- Do not skip cancellation tokens.
- Do not omit ownership constraints from queries/mutations.
- Do not move business invariants into the endpoint or trust the UI to enforce them.
- Do not introduce repository abstractions when the current handler uses `ApplicationDbContext` directly and no demonstrated need exists.
- Do not return raw EF entities.
- Do not invent route prefixes: `api/` is applied globally.
