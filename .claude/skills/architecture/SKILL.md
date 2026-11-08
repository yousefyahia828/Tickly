---
name: architecture
description: Understand Tickly's solution structure, module boundaries, endpoint registration, dependencies, and enforced architecture rules before making structural changes.
---

# Tickly architecture

## Snapshot
Tickly is a .NET 10 + React/Vite full-stack todo-list application. The backend currently lives in one ASP.NET Core project (`src/Tickly.Api`), organized by business capability rather than separate Domain/Application/Infrastructure projects. Avoid imposing a textbook Clean Architecture project split that the repository does not have.

## Project map
- `src/Tickly.Api/`: API, application handlers, domain model, EF Core persistence, background jobs, auth, realtime, outbox, and infrastructure registration.
- `src/Tickly.Web/`: React 19/Vite 8 starter template using JavaScript and JSX.
- `tests/Tickly.UnitTests/`: unit tests.
- `tests/Tickly.ArchitectureTests/`: architecture guardrails.
- Root `Directory.Packages.props`: central .NET package versions.

## Backend boundaries
Capabilities include:
- `Todos/`: todo entity, errors, filters, feature handlers/endpoints, domain events.
- `Users/`: user entity, auth/profile features, token entities, domain events.
- `Notifications/`: notification entity/service/features/domain events.
- `Scoring/`: scoring model, service, calculations, feature(s), event handlers.
Shared technical concerns live under `Common/`, `Database/`, `Authentication/`, `Authorization/`, `BackgroundJobs/`, `Outbox/`, and `Realtime/`.

The repository uses capability-first organization. Put new behavior beside its owning capability unless it is genuinely cross-cutting.

## Request flow
1. `Program.cs` configures logging/OpenAPI, calls `AddApplication()`, `AddPresentation()`, and `AddInfrastructure(...)`, registers endpoints, then maps endpoints under `api/`.
2. `DependencyInjection.cs` registers CQRS handlers and pipeline behaviors, validators, services, EF Core, auth, Quartz, email, and telemetry.
3. Endpoint discovery scans the assembly for concrete `IEndpoint` implementations (`Common/Endpoints/EndpointExtensions.cs`).
4. Endpoint maps HTTP input to a command/query, sends it through `ISender`, and translates the result into an HTTP response.
5. Handler implements use-case orchestration; domain entity methods own state transitions and invariants; `ApplicationDbContext` persists changes.
6. Domain events are converted to outbox messages by the EF interceptor; background jobs process outbox and scheduled work.

## Enforced architecture constraints
Read `tests/Tickly.ArchitectureTests/ColocationTests.cs`, `DesignTests.cs`, `NamingConventionTests.cs`, `ModuleDependencyTests.cs`, and `VisibiltyTests.cs` when touching structure.
Observed rules include:
- Commands, queries, handlers, and validators are nested in the same static feature class.
- Feature classes are static.
- Handler, endpoint, domain event, domain-event-handler, and entity implementations are sealed where tested.
- Command types end in `Command`; query types end in `Query`; handlers end in `Handler`; domain events and handlers use the corresponding suffixes.
- Avoid introducing public visibility when existing conventions use internal types.

## Frontend boundary
`Tickly.Web` currently has only the Vite starter app (`App.jsx`, `App.css`, `index.css`, `main.jsx`). No established feature/component folder scheme or routing convention exists yet. For new frontend work, first inspect the latest frontend code and follow any conventions established by earlier feature work. Do not assume a router, query cache, design system, or TypeScript configuration exists.

## Reference files
- `src/Tickly.Api/Program.cs`
- `src/Tickly.Api/DependencyInjection.cs`
- `src/Tickly.Api/Common/Endpoints/EndpointExtensions.cs`
- `src/Tickly.Api/Database/ApplicationDbContext.cs`
- `tests/Tickly.ArchitectureTests/ColocationTests.cs`
- `tests/Tickly.ArchitectureTests/DesignTests.cs`
- `tests/Tickly.ArchitectureTests/NamingConventionTests.cs`
- `src/Tickly.Web/package.json`
- `src/Tickly.Web/src/main.jsx`

## Guidance
Do not add a new architectural layer just to satisfy a generic pattern. Explain why a change belongs in a capability, a shared technical folder, or the frontend before moving code.
