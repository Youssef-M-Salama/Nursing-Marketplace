using System.Reflection;
using System.Text.Json;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NursingMarketplace.Api.Swagger;

public sealed class NonNullableSchemaFilter : ISchemaFilter
{
    private static readonly NullabilityInfoContext Nullability = new();

    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema.Properties is null || schema.Properties.Count == 0)
        {
            return;
        }

        if (context.Type.Namespace?.StartsWith(
                "NursingMarketplace.Business",
                StringComparison.Ordinal) != true)
        {
            return;
        }

        foreach (var property in context.Type.GetProperties(
                     BindingFlags.Public | BindingFlags.Instance))
        {
            var nullability = Nullability.Create(property);

            if (nullability.WriteState != NullabilityState.NotNull)
            {
                continue;
            }

            var jsonName = JsonNamingPolicy.CamelCase.ConvertName(property.Name);

            if (schema.Properties.ContainsKey(jsonName)
                && schema.Required is not null)
            {
                schema.Required.Add(jsonName);
            }
        }
    }
}
