# Tickly — Claude Code Project Guide

> This file belongs at the solution/repository root as `CLAUDE.md`.
> Reusable Claude Code skills live under `.claude/skills/`.

## Mission
Work as an experienced engineer on Tickly, a full-stack todo-list application. Make focused, repository-consistent changes. Learn from the actual implementation before proposing abstractions or adding dependencies.

## Repository map
- `src/Tickly.Api/` — ASP.NET Core 10 API and application code. Features are organized by business capability (`Todos`, `Users`, `Notifications`, `Scoring`).
- `src/Tickly.Web/` — React 19 + Vite 8 starter frontend. It is currently the uncustomized JavaScript/JSX Vite template, not a mature frontend architecture.
- `tests/Tickly.UnitTests/` — xUnit handler/domain/service tests using SQLite in-memory, NSubstitute, and Shouldly.
- `tests/Tickly.ArchitectureTests/` — ArchUnitNET/xUnit rules that enforce structural conventions.
- `Directory.Packages.props` — centrally managed .NET package versions.
- `docker-compose.yml` and related files — local container orchestration.

## Task modes

Choose the mode before exploring:

- **Investigation / tracing:** answer questions about existing behavior without changing code. Follow `.claude/skills/feature-tracing/SKILL.md`. Keep the scope narrow and stop when the requested path is proven.
- **Implementation:** make a requested change. Read only the relevant implementation skills and nearby reference code.
- **Review:** inspect the diff and relevant surrounding code; do not modify files.

Do not turn an investigation request into an implementation task. Do not edit application code during investigation unless explicitly asked.

## First-task workflow
1. Classify the task mode first (investigation, implementation, or review), then classify the affected area: backend, frontend, cross-stack, persistence, infrastructure, or tests.
2. Read the matching skill(s) in `.claude/skills/` before implementation.
3. Inspect only the nearest relevant feature and its tests. Start with the reference paths listed in the skill.
4. Trace the real request/data flow and verify assumptions against source. Do not assume a convention merely because it is common.
5. Make the smallest coherent change. Preserve the current architecture and public contracts unless the task explicitly requires changing them.
6. Add/update tests at the layer where behavior belongs.
7. Run the narrowest relevant checks, then broader checks when practical. Report exactly what was and was not run.

## Repository exploration policy
- Do not scan the whole repository by default.
- Do not read every feature to understand one feature. Find the closest equivalent and inspect its dependencies only as needed.
- Use skills as an index and implementation guide, not as a substitute for verifying source.
- Search for symbols and references before opening large files.
- Do not repeatedly rediscover facts already established during the task.
- Expand exploration only when a real dependency or architectural boundary requires it.
- Never invent frontend architecture that is not present. `Tickly.Web` currently contains only the Vite starter shell; routing, API clients, state libraries, component libraries, and form libraries are not yet established.

## Architecture facts observed in this snapshot
- Backend is a single `Tickly.Api` ASP.NET Core Web SDK project targeting `net10.0`.
- CQRS uses the `Josephan.CQRS.FunctionalResults` package. Commands/queries, handlers, validators, and endpoint classes are generally nested inside static feature classes.
- Business features are colocated by capability under `src/Tickly.Api/<Capability>/Features/`.
- Minimal API endpoints implement `IEndpoint`; `Program.cs` maps them under the `api/` route group.
- EF Core uses PostgreSQL in the application, snake_case naming, assembly-scanned entity configurations, and a domain-event-to-outbox interceptor.
- Unit tests use a shared open SQLite in-memory connection per test fixture; architecture tests explicitly enforce conventions.
- Frontend is React + Vite using `.jsx`/`.js`, ES modules, React StrictMode, and ESLint. No TypeScript, router, API client, CSS framework, UI kit, or state-management library is present in the supplied snapshot.
- API exposes SignalR hubs at `hubs/email-notification` and `hubs/notifications`.

## Hard rules
- Follow existing architecture and architecture tests; do not move request/handler/validator types out of their feature class.
- Do not add packages, frameworks, base classes, generic abstractions, or folder layers without a concrete need and explicit justification.
- Do not modify migrations by hand unless specifically asked; use EF tooling and inspect generated diffs.
- Do not weaken authorization, validation, ownership checks, rate limits, or cookie security to make a flow work.
- Never put secrets, connection strings, tokens, or real credentials in source, examples, logs, or generated documentation.
- Keep backend and frontend contracts aligned. Verify endpoint route, HTTP method, request shape, response shape, auth requirements, and error format from source.
- Treat the current frontend as a starter template: establish patterns deliberately and consistently as features are introduced; don't claim the repository already has patterns that it does not.

## Skills index
- `feature-tracing` — source-grounded, minimal-cost tracing of an existing feature without modifying code.
- `architecture` — solution map and boundaries.
- `dotnet-conventions` — C# style and project conventions.
- `cqrs-feature` — adding backend commands, queries, validators, and endpoints.
- `domain-modeling` — entities, invariants, and domain events.
- `result-pattern` — functional Result/error propagation.
- `efcore-persistence` — DbContext, mapping, queries, migrations, and outbox.
- `testing` — unit and architecture tests.
- `frontend-react-vite` — React/Vite frontend implementation rules.
- `frontend-api-integration` — browser-to-API/auth/realtime integration.
- `fullstack-use-case` — end-to-end feature workflow.

## Validation commands
Run from the relevant directory:
- Frontend install: `npm ci` in `src/Tickly.Web/` (only if dependencies need restoring).
- Frontend lint: `npm run lint` in `src/Tickly.Web/`.
- Frontend production build: `npm run build` in `src/Tickly.Web/`.
- Backend tests: `dotnet test Tickly.slnx` from repository root (or target a specific test project for faster feedback).
- Backend build: `dotnet build Tickly.slnx`.
- Do not report a command as passing unless you actually ran it and observed success.

## Completion report
Summarize changed files, key design decisions, tests/checks executed, results, and any unresolved assumptions. Mention any behavior or architectural decision that needs human confirmation.
