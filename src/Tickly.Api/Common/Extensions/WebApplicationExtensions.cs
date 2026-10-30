using Scalar.AspNetCore;

namespace Tickly.Api.Common.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication MapOpenApiWithScalar(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference();

        return app;
    }
}