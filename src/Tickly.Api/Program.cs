using Microsoft.AspNetCore.HttpOverrides;
using Tickly.Api;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Common.Middlewares;
using Tickly.Api.Realtime;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddOpenTelemetry(o =>
{
    o.IncludeFormattedMessage = true;
    o.IncludeScopes = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiWithAuth();

builder.Services
    .AddApplication()
    .AddPresentation()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddRateLimitingInternal(builder.Configuration);

builder.Services.AddSignalR();

builder.Services.AddEndpoints();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseMiddleware<ServerTimeMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApiWithScalar();

    app.ApplyMigrations();
}

if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true")
{
    app.UseHttpsRedirection();
}

app.UseExceptionHandler();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapEndpoints(app.MapGroup("api/"));

app.MapHub<EmailNotificationsHub>("hubs/email-notification");
app.MapHub<InAppNotificationsHub>("hubs/notifications");
app.MapHub<ProgressNotificationsHub>("/hubs/progress");

app.Run();

