---
name: efcore-persistence
description: Work with Tickly's EF Core DbContext, PostgreSQL mappings, query patterns, migrations, and outbox integration.
---

# Tickly persistence

## Current persistence design
- `ApplicationDbContext` is in `src/Tickly.Api/Database/`.
- Production database provider is PostgreSQL via Npgsql.
- Naming convention is snake_case.
- Entity configurations are discovered with `ApplyConfigurationsFromAssembly(...)`.
- Domain event conversion is integrated through `ConvertDomainEventsToOutboxMessagesInterceptor`.
- Production connection string comes from configuration (`ConnectionStrings:Database`).

## Mapping rules
- Add/modify `IEntityTypeConfiguration<T>` classes under `Database/Configurations/`.
- Keep configuration explicit: keys, required fields, lengths, indexes, relationships, delete behavior, and conversions should be visible.
- Follow existing naming conventions and schema assignment in `Database/Schemas.cs`.
- Do not rely on EF convention where a neighboring entity has explicit configuration.
- Preserve domain encapsulation (private setters/private constructor) and test materialization behavior.

## Query rules
- Use `AsNoTracking()` for read-only queries.
- Filter by authenticated owner (`UserId`) in the database query, not after materialization.
- Project to response DTOs in SQL when possible.
- Pass cancellation tokens to async EF operations.
- Use stable ordering when paginating; cursor-based pagination must use a deterministic order and matching cursor predicate.
- Avoid loading unbounded collections.
- Do not use client-side evaluation for database filters/order.

## Migrations
- Inspect current model and existing migrations before schema changes.
- Use the repository's EF tooling and configured startup project/context to generate migrations; inspect generated migration and snapshot.
- Never edit historical migrations to represent a new schema state.
- Include migration and snapshot changes in the same change.
- Do not run destructive database commands against shared/production environments.
- If tooling/configuration is unavailable, explain the blocker instead of fabricating a migration.

## Tests
Unit tests configure SQLite in-memory through `BaseHandlerTest`; this is a test provider and not proof that PostgreSQL-specific features behave identically. Check `SqliteModelCustomizer.cs` for provider-specific adjustments. Add or adapt tests when mapping behavior changes.

## References
- `src/Tickly.Api/Database/ApplicationDbContext.cs`
- `src/Tickly.Api/Database/Configurations/`
- `src/Tickly.Api/Database/Schemas.cs`
- `src/Tickly.Api/Outbox/ConvertDomainEventsToOutboxMessagesInterceptor.cs`
- `tests/Tickly.UnitTests/BaseHandlerTest.cs`
- `tests/Tickly.UnitTests/SqliteModelCustomizer.cs`
