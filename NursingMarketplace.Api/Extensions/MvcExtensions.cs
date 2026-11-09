using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Validation;

namespace NursingMarketplace.Api.Extensions;

public static class MvcExtensions
{
    public static IServiceCollection AddApiControllers(
        this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory =
                ProblemDetailsInvalidModelStateFactory.Create;
        });

        return services;
    }
}
