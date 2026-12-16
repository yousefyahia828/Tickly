using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Quartz;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Tickly.Api.BackgroundJobs;
using Tickly.Api.Common.Behaviors;
using Tickly.Api.Common.Email;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Notifications;
using Tickly.Api.Outbox;
using Tickly.Api.Pomodoro;
using Tickly.Api.Scoring;
using Tickly.Api.Settings;
using Tickly.Api.Todos;
using Tickly.Api.Users;
using ISender = FluentEmail.Core.Interfaces.ISender;

namespace Tickly.Api;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplication()
        {
            var assembly = Assembly.GetExecutingAssembly();

            services.AddCQRS(options =>
            {
                options.AddHandlersFromAssemblies(assembly);

                options.AddCommandBehavior(typeof(CommandLoggingBehavior<,>));
                options.AddQueryBehavior(typeof(QueryLoggingBehavior<,>));
                options.AddBehavior(typeof(ValidationBehavior<,>));
            });

            services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

            return services;
        }

        public IServiceCollection AddPresentation()
        {
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddProblemDetails();

            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            return services;
        }

        public IServiceCollection AddInfrastructure(IConfiguration configuration)
        {
            services
                .AddServices()
                .ConfigureOptions()
                .AddObservability()
                .AddAuthenticationInternal(configuration)
                .AddAuthorizationInternal()
                .AddDatabase(configuration)
                .AddFluentEmail(configuration)
                .AddQuartz(configuration);

            return services;
        }

        private IServiceCollection AddServices()
        {
            services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
            services.AddScoped<IEmailSender, EmailSender>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<IScoreService, ScoreService>();
            services.AddScoped<ITodoModificationGuard, TodoModificationGuard>();
            services.AddScoped<IProgressNotifier, SignalRProgressNotifier>();

            return services;
        }

        private IServiceCollection ConfigureOptions()
        {
            services.ConfigureOptionsWithDataAnnotationsValidation<RefreshTokenSettings>(
                RefreshTokenSettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<AppSettings>(
                AppSettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<IdentitySettings>(
                IdentitySettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<OutboxSettings>(
                OutboxSettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<TodoSettings>(
                TodoSettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<PomodoroSettings>(
                PomodoroSettings.SectionName);

            services.ConfigureOptionsWithDataAnnotationsValidation<ScoringSettings>(
                ScoringSettings.SectionName);

            return services;
        }

        private IServiceCollection AddDatabase(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("Database");

            services.AddSingleton<ConvertDomainEventsToOutboxMessagesInterceptor>();

            services.AddDbContext<ApplicationDbContext>((sp, o) =>
                o.UseNpgsql(connectionString)
                .AddInterceptors(
                    sp.GetRequiredService<ConvertDomainEventsToOutboxMessagesInterceptor>())
                .UseSnakeCaseNamingConvention());


            services.AddSingleton(_ => new NpgsqlDataSourceBuilder(connectionString).Build());

            return services;
        }

        private IServiceCollection AddObservability()
        {
            services.AddOpenTelemetry()
                .ConfigureResource(r => r.AddService("Tickly.Api"))
                .WithTracing(tracing =>
                    tracing
                        .AddHttpClientInstrumentation()
                        .AddAspNetCoreInstrumentation()
                        .AddEntityFrameworkCoreInstrumentation()
                        //.AddNpgsql()
                        .AddQuartzInstrumentation())
                .WithMetrics(metrics =>
                    metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddNpgsqlInstrumentation())
                .UseOtlpExporter();

            return services;
        }

        private IServiceCollection AddAuthenticationInternal(IConfiguration configuration)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.RequireHttpsMetadata = false;
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!)),
                        ValidIssuer = configuration["Jwt:Issuer"],
                        ValidAudience = configuration["Jwt:Audience"],
                        ClockSkew = TimeSpan.Zero
                    };
                    o.Events.OnMessageReceived = context =>
                    {
                        if (context.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = context.Request.Query["access_token"];
                        }

                        return Task.CompletedTask;
                    };
                });

            services.AddHttpContextAccessor();
            services.AddScoped<IUserContext, UserContext>();
            services.AddScoped<IClientInfo, ClientInfo>();
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddSingleton<ITokenProvider, TokenProvider>();
            services.AddSingleton<LinkFactory>();

            return services;
        }

        private IServiceCollection AddAuthorizationInternal()
        {
            services.AddSingleton<IAuthorizationHandler, EmailVerifiedHandler>();

            services.AddAuthorizationBuilder()
                .AddPolicy(Policies.EmailVerified, builder =>
                    builder.AddRequirements(new EmailVerifiedRequirement()));
            return services;
        }

        private IServiceCollection AddFluentEmail(IConfiguration configuration)
        {
            services.AddFluentEmail(
                configuration["Email:SenderEmail"],
                configuration["Email:SenderName"]);

            services.AddHttpClient<BrevoSender>(client =>
            {
                client.BaseAddress = new Uri("https://api.brevo.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            services.AddTransient<ISender>(sp => sp.GetRequiredService<BrevoSender>());

            return services;
        }

        private IServiceCollection AddQuartz(IConfiguration configuration)
        {
            services.AddQuartz(options =>
            {
                options.UsePersistentStore(store =>
                {
                    store.UsePostgres(configuration.GetConnectionString("Database")!);
                    store.UseSystemTextJsonSerializer();
                    store.ConfigureStore(storeOptions =>
                    {
                        storeOptions.SchemaProvisioning = SchemaProvisioning.CreateIfMissing;
                        storeOptions.TablePrefix = "qrtz.qrtz_";
                    });
                });
            });

            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

            services.AddHostedService<RecurringJobScheduler>();

            return services;
        }
    }
}
