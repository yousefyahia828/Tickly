using Tickly.Api;
using Tickly.Api.Common.Extensions;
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApiWithScalar();

    app.ApplyMigrations();
}

app.UseHttpsRedirection();

app.UseExceptionHandler();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapEndpoints(app.MapGroup("api/"));

app.MapHub<EmailNotificationsHub>("hubs/email-notification");
app.MapHub<InAppNotificationsHub>("hubs/notifications");

app.Run();

