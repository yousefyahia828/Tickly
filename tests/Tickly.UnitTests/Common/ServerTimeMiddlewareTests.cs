using System.Globalization;
using Microsoft.AspNetCore.Http;
using Tickly.Api.Common;
using Tickly.Api.Common.Middlewares;

namespace Tickly.UnitTests.Common;

public sealed class ServerTimeMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_Should_AddServerTimeHeaderInUnixMilliseconds()
    {
        // Arrange
        var now = new DateTime(2026, 12, 16, 10, 30, 15, 250, DateTimeKind.Utc);
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(now);

        var nextCalled = false;
        var middleware = new ServerTimeMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = new DefaultHttpContext();

        // Act
        await middleware.InvokeAsync(context, dateTimeProvider);

        // Assert
        nextCalled.ShouldBeTrue();

        var expected = new DateTimeOffset(now).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        context.Response.Headers[ServerTimeMiddleware.HeaderName].ToString().ShouldBe(expected);
    }
}
