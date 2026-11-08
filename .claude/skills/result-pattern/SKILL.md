---
name: result-pattern
description: Propagate Tickly functional Result values and business errors from handlers through minimal API endpoints without exceptions for expected failures.
---

# Tickly Result and error handling

## Established approach
CQRS handlers return `Task<Result<T>>` (or the corresponding non-generic result form). Expected business failures are represented by error values and returned directly. Endpoints translate the result to HTTP using `Match`, `Map`, and `CustomResults.Problem`.

## Rules
- Follow the exact return type of the neighboring command/query handler.
- Return capability-specific errors (for example `TodoItemErrors.NotFound(...)`, `UserErrors.InvalidCredentials`) for expected business conditions.
- Do not throw exceptions for normal validation, not-found, conflict, forbidden, or invalid-credential outcomes.
- Keep HTTP translation in the endpoint, not in the handler.
- Use `result.Match(success => ..., CustomResults.Problem)` when the endpoint needs to map success and failure.
- Use `result.Map(...).Match(...)` when projecting a successful handler result to a narrower HTTP response.
- Do not manually reconstruct or discard error metadata.
- Use FluentValidation for request validation and the registered validation pipeline; do not duplicate validation logic without a domain reason.
- Unexpected faults should flow to the global exception handler and be logged; do not catch-and-return-success.

## References
- `src/Tickly.Api/Common/CustomResults.cs`
- `src/Tickly.Api/Common/GlobalExceptionHandler.cs`
- `src/Tickly.Api/Todos/Features/Create.cs`
- `src/Tickly.Api/Todos/Features/GetById.cs`
- `src/Tickly.Api/Users/Features/Auth/Login.cs`
- `src/Tickly.Api/Users/UserErrors.cs`
- `src/Tickly.Api/Todos/TodoItemErrors.cs`

## Tests
Assert both `IsSuccess`/`IsFailure` and the expected error identity/metadata using the existing Shouldly helpers. Test that failure paths do not persist unintended state.
