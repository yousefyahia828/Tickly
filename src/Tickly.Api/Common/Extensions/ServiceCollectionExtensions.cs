namespace Tickly.Api.Common.Extensions;

internal static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        internal IServiceCollection AddOpenApiWithAuth()
        {
            services.AddOpenApi(options =>
            {
                options.CreateSchemaReferenceId = jsonTypeInfo =>
                    jsonTypeInfo.Type.FullName!.Replace("+", ".");

                options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
            });

            return services;
        }

        internal IServiceCollection AddCorsInternal(IConfiguration configuration)
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.Select(o => o.TrimEnd('/')).ToArray() ?? [];

            services.AddCors(options => options.AddDefaultPolicy(policy =>
                policy
                    .WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()));

            return services;
        }

        internal IServiceCollection ConfigureOptionsWithDataAnnotationsValidation<TOptoins>(
            string sectionName)
            where TOptoins : class
        {
            services
                .AddOptions<TOptoins>()
                .BindConfiguration(sectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            return services;
        }
    }
}
