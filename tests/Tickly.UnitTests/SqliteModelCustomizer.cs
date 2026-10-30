namespace Tickly.UnitTests;

using Microsoft.EntityFrameworkCore.Infrastructure;
using Tickly.Api.Todos;

internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies)
    : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        // Runs your normal OnModelCreating + configurations first
        base.Customize(modelBuilder, context);

        // Then strip what SQLite can't handle
        modelBuilder.Entity<TodoItem>().Ignore("SearchVector");
    }
}