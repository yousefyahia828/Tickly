---
name: testing
description: Add and run Tickly unit and architecture tests using xUnit, SQLite in-memory, NSubstitute, Shouldly, and ArchUnitNET.
---

# Tickly testing

## Test projects and tools
- `Tickly.UnitTests`: xUnit, Shouldly, NSubstitute, EF Core SQLite in-memory.
- `Tickly.ArchitectureTests`: xUnit + ArchUnitNET and direct reflection-based convention tests.
- Package versions are centrally managed in `Directory.Packages.props`.

## Handler test pattern
Start with `BaseHandlerTest` and inspect a nearby test:
- `tests/Tickly.UnitTests/BaseHandlerTest.cs` keeps one SQLite in-memory connection open for the fixture lifetime, creates `ApplicationDbContext`, and wires the outbox interceptor.
- `tests/Tickly.UnitTests/Todos/ScoredTodoHandlerTests.cs`
- `tests/Tickly.UnitTests/Users/Auth/LoginHandlerTests.cs`
- `tests/Tickly.UnitTests/Users/Info/ChangeNameHandlerTests.cs`

Typical test:
1. Arrange a context and seed required entities.
2. Substitute external dependencies with NSubstitute.
3. Instantiate the nested handler directly.
4. Call `Handle(command, CancellationToken.None)`.
5. Assert success/error and persisted state.
6. Clear tracking/reload when verifying database changes.

## Style
- Test classes are sealed.
- Test names describe action, condition, and expected outcome.
- Use Arrange/Act/Assert comments where helpful; follow neighboring test density.
- Use Shouldly assertions and existing custom assertion extensions (`ShouldContainThatItem`).
- Use deterministic/fake time through `IDateTimeProvider` for time-sensitive behavior.
- Prefer real SQLite-backed EF behavior over mocking DbContext/DbSet.
- Substitute only external collaborators or services whose behavior is not the subject of the test.
- Cover successful path, validation/business failure, ownership/security boundary, and no-unintended-persistence where relevant.

## Architecture tests
Before structural changes, inspect all relevant architecture tests. These tests are authoritative and may fail if a new class violates naming, colocation, sealing, visibility, or dependency rules.
- `tests/Tickly.ArchitectureTests/ColocationTests.cs`
- `tests/Tickly.ArchitectureTests/DesignTests.cs`
- `tests/Tickly.ArchitectureTests/NamingConventionTests.cs`
- `tests/Tickly.ArchitectureTests/ModuleDependencyTests.cs`
- `tests/Tickly.ArchitectureTests/VisibiltyTests.cs`

## Frontend testing status
No frontend test runner or testing library is configured in the supplied `Tickly.Web/package.json`. Do not claim frontend tests exist or add a test stack automatically. If a task needs frontend tests, first propose a minimal compatible test setup and add it only when justified/approved by project scope.
