using System.Globalization;

namespace Tickly.Api.Common.Middlewares;

// Stamps every response with the server's current UTC time (Unix milliseconds). The web app uses it to correct for a
// device clock that is ahead of or behind the server, so the "due in" labels agree with the notifications.
internal sealed class ServerTimeMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Server-Time";

    public Task InvokeAsync(HttpContext context, IDateTimeProvider dateTimeProvider)
    {
        var utcNow = new DateTimeOffset(DateTime.SpecifyKind(dateTimeProvider.UtcNow, DateTimeKind.Utc));

        context.Response.Headers[HeaderName] =
            utcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);

        return next(context);
    }
}
