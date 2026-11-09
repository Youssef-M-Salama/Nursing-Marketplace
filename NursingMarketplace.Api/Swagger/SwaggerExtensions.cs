using Microsoft.OpenApi;

namespace NursingMarketplace.Api.Swagger;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerDocumentation(
        this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Nursing Marketplace API",
                Version = "v1",
                Description = "Nursing Marketplace REST API"
            });

            var apiXml = Path.Combine(
                AppContext.BaseDirectory,
                $"{typeof(SwaggerExtensions).Assembly.GetName().Name}.xml");

            if (File.Exists(apiXml))
            {
                options.IncludeXmlComments(
                    apiXml,
                    includeControllerXmlComments: true);
            }

            var businessXml = Path.Combine(
                AppContext.BaseDirectory,
                "NursingMarketplace.Business.xml");

            if (File.Exists(businessXml))
            {
                options.IncludeXmlComments(businessXml);
            }

            options.CustomOperationIds(description =>
                $"{description.ActionDescriptor.RouteValues["controller"]}_"
                + description.ActionDescriptor.RouteValues["action"]);

            options.SupportNonNullableReferenceTypes();
            options.SchemaFilter<NonNullableSchemaFilter>();
            options.OperationFilter<ProblemResponseExampleFilter>();

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your JWT access token."
            });

            options.AddSecurityRequirement(document =>
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
        });

        return services;
    }

    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(
                "/swagger/v1/swagger.json",
                "Nursing Marketplace API v1");
        });

        return app;
    }
}
