---
name: domain-modeling
description: Model Tickly business entities, state transitions, invariants, and domain events consistently with existing aggregates.
---

# Tickly domain modeling

## Existing style
Entities inherit from `Common/Entity` and are generally sealed. Constructors may be private for EF Core. State is exposed through private setters/init accessors; creation occurs through static factory methods such as `TodoItem.Create(...)`. Behavior is expressed through methods (`Complete`, `Reopen`, `Reschedule`, `Update`) rather than public mutable properties.

## Rules
- Place an entity and its domain concepts in its owning capability folder.
- Keep invariants and valid state transitions in entity methods, not UI code or HTTP endpoints.
- Use static factory methods when creation requires invariants, generated IDs, or domain events.
- Use private setters and controlled mutation; don't expose public setters to simplify mapping.
- Raise domain events through the base `Entity` mechanism and use event types ending in `DomainEvent`.
- Event handlers should be sealed and end in `DomainEventHandler`; follow existing dispatch/registration mechanisms.
- Use `IDateTimeProvider` at application orchestration boundaries and pass the time into domain methods. Avoid direct system-clock calls in production domain behavior.
- Keep domain entities independent of HTTP and frontend concepts.
- Expected domain failures should use capability-specific error definitions and the functional Result pattern.

## References
- `src/Tickly.Api/Common/Entity.cs`
- `src/Tickly.Api/Todos/TodoItem.cs`
- `src/Tickly.Api/Todos/TodoItemErrors.cs`
- `src/Tickly.Api/Todos/DomainEvents/`
- `src/Tickly.Api/Scoring/ScoreEvent.cs`
- `src/Tickly.Api/Users/User.cs`

## Change checklist
- What invariants must always hold?
- Can this transition be called twice safely?
- Does it raise a domain event, and is that event necessary?
- Are time and generated IDs supplied/created consistently?
- Are tests covering both successful and rejected transitions?
- Does EF Core configuration support private state and required constraints?
