---
name: dotnet-conventions
description: Apply Tickly's C#/.NET conventions, naming, visibility, dependency injection, async, and code organization.
---

# Tickly .NET conventions

## Target and package management
- API targets `net10.0`, nullable reference types and implicit usings are enabled.
- Package versions are centrally managed in root `Directory.Packages.props`. Add a `PackageVersion` there only when a new dependency is genuinely required, and use a package reference in the relevant `.csproj`.
- Do not add per-project package versions that bypass central management.

## Naming and organization
- Use capability-first folders (`Todos`, `Users`, `Notifications`, `Scoring`).
- Feature files are named after the use case (`Create.cs`, `GetById.cs`, `Complete.cs`).
- Feature types are nested in a `public static class FeatureName`.
- Request types use `Command`, `Query`, or `Request` as appropriate; CQRS request names follow architecture tests.
- Handlers end in `Handler`; validators are `Validator`; endpoints are `Endpoint`.
- Use sealed concrete classes for handlers, endpoint implementations, entities, domain events, and event handlers as enforced by architecture tests.
- Keep implementation types internal where the existing feature does so. Do not widen visibility without a reason.
- Use file-scoped namespaces, primary constructors where they improve consistency with nearby code, records for request/response DTOs, and collection expressions where the project already uses them.

## Dependency injection
- Register application-wide services in `DependencyInjection.cs` through the existing extension methods.
- CQRS handlers are discovered from the executing assembly; validators are assembly-scanned with internal types included.
- Avoid ad-hoc service locator patterns. Inject dependencies through constructors/primary constructors.
- Follow existing lifetimes and verify whether a dependency is stateless/thread-safe before changing lifetime.

## Async and cancellation
- Make I/O asynchronous and pass the supplied `CancellationToken` to EF Core, sender, and other async operations.
- Avoid `.Result`, `.Wait()`, and unnecessary `Task.Run`.
- Use `AsNoTracking()` for read-only EF queries when appropriate.
- Keep query projections in the database where practical rather than loading full aggregates just to construct response DTOs.

## Configuration and time
- Use options classes and the existing options validation approach for configuration.
- Use `IDateTimeProvider` for application/domain time decisions rather than calling `DateTime.UtcNow` inside production handlers/entities.
- Persist and name UTC values consistently (`...Utc`, `CreatedOnUtc`, `DueOnUtc`).
- Never hardcode credentials. Do not expose secrets from configuration.

## Logging and errors
- Use existing logging/pipeline behaviors and structured logging conventions.
- Represent expected business failures with the established error/Result pattern, not exceptions.
- Let the global exception handler handle unexpected exceptions; do not catch and suppress exceptions.
- Avoid logging credentials, tokens, passwords, or personal data.

## Before editing
Inspect a neighboring feature and the relevant architecture test. The architecture tests are executable documentation and take precedence over generic preferences.
