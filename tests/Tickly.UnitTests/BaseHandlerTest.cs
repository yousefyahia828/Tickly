using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Reflection;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Outbox;

namespace Tickly.UnitTests;

public abstract class BaseHandlerTest : IDisposable
{
    protected static readonly Assembly WebApiAssembly = typeof(Api.DependencyInjection).Assembly;

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    protected BaseHandlerTest()
    {
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);

        var outboxInterceptor = new ConvertDomainEventsToOutboxMessagesInterceptor(
            dateTimeProvider);

        // The in-memory database lives only as long as this connection stays open
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteModelCustomizer>()
            .AddInterceptors(outboxInterceptor)
            .UseSnakeCaseNamingConvention()
            .Options;

        using var context = new ApplicationDbContext(_options);
        context.Database.EnsureCreated();
    }

    protected ApplicationDbContext CreateDbContext() => new(_options);

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }
}