using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using NursingMarketplace.Business.Dtos.Common;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NursingMarketplace.Api.Swagger;

public sealed class ProblemResponseExampleFilter : IOperationFilter
{
    private const string ProblemContentType = "application/problem+json";

    private static readonly int[] ProblemStatusCodes =
        [400, 401, 403, 404, 409, 423, 429, 500];

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var responses = operation.Responses
            ??= new OpenApiResponses();

        var examples = context.MethodInfo
            .GetCustomAttributes<ProblemResponseExampleAttribute>(inherit: true)
            .ToArray();

        foreach (var statusCode in ProblemStatusCodes)
        {
            var statusKey = statusCode.ToString(CultureInfo.InvariantCulture);

            if (responses.TryGetValue(statusKey, out var response))
            {
                NormalizeProblemResponse(response, context);
            }
        }

        EnsureInternalErrorResponse(responses, context);

        foreach (var group in examples.GroupBy(example => example.StatusCode))
        {
            var statusKey = group.Key.ToString(CultureInfo.InvariantCulture);

            if (!responses.TryGetValue(statusKey, out var response))
            {
                response = new OpenApiResponse { Description = "Error response." };
                responses[statusKey] = response;
            }

            var mediaType = GetProblemMediaType(response, context);
            mediaType.Examples ??= new Dictionary<string, IOpenApiExample>();

            foreach (var example in group)
            {
                mediaType.Examples[example.Code] = new OpenApiExample
                {
                    Summary = example.Title,
                    Value = BuildExample(example)
                };
            }
        }

        AddDefaultExample(
            responses,
            context,
            401,
            "UNAUTHORIZED",
            "Unauthorized");

        AddDefaultExample(
            responses,
            context,
            403,
            "FORBIDDEN",
            "Forbidden");

        AddDefaultExample(
            responses,
            context,
            500,
            "INTERNAL_ERROR",
            "An unexpected error occurred.");
    }

    private static void EnsureInternalErrorResponse(
        OpenApiResponses responses,
        OperationFilterContext context)
    {
        const string statusKey = "500";

        if (!responses.TryGetValue(statusKey, out var response))
        {
            response = new OpenApiResponse
            {
                Description = "An unexpected error occurred."
            };
            responses[statusKey] = response;
        }

        NormalizeProblemResponse(response, context);
    }

    private static void NormalizeProblemResponse(
        IOpenApiResponse response,
        OperationFilterContext context)
    {
        var content = GetOrCreateContent(response);

        if (content.ContainsKey(ProblemContentType))
        {
            return;
        }

        var schema = content.Values.FirstOrDefault()?.Schema
            ?? context.SchemaGenerator.GenerateSchema(
                typeof(ProblemResponse),
                context.SchemaRepository);

        content[ProblemContentType] = new OpenApiMediaType
        {
            Schema = schema
        };

        content.Remove("application/json");
    }

    private static OpenApiMediaType GetProblemMediaType(
        IOpenApiResponse response,
        OperationFilterContext context)
    {
        var content = GetOrCreateContent(response);

        if (content.TryGetValue(ProblemContentType, out var mediaType))
        {
            mediaType.Schema ??= context.SchemaGenerator.GenerateSchema(
                typeof(ProblemResponse),
                context.SchemaRepository);

            return mediaType;
        }

        var schema = content.Values.FirstOrDefault()?.Schema
            ?? context.SchemaGenerator.GenerateSchema(
                typeof(ProblemResponse),
                context.SchemaRepository);

        mediaType = new OpenApiMediaType
        {
            Schema = schema
        };

        content[ProblemContentType] = mediaType;
        content.Remove("application/json");

        return mediaType;
    }

    private static void AddDefaultExample(
        OpenApiResponses responses,
        OperationFilterContext context,
        int statusCode,
        string code,
        string title)
    {
        var statusKey = statusCode.ToString(CultureInfo.InvariantCulture);

        if (!responses.TryGetValue(statusKey, out var response))
        {
            return;
        }

        var mediaType = GetProblemMediaType(response, context);
        mediaType.Examples ??= new Dictionary<string, IOpenApiExample>();

        if (mediaType.Examples.Count > 0)
        {
            return;
        }

        mediaType.Examples[code] = new OpenApiExample
        {
            Summary = title,
            Value = BuildExample(
                new ProblemResponseExampleAttribute(
                    statusCode,
                    code,
                    title))
        };
    }

    private static IDictionary<string, OpenApiMediaType> GetOrCreateContent(
        IOpenApiResponse response)
    {
        if (response.Content is { } content)
        {
            return content;
        }

        if (response is OpenApiResponse concrete)
        {
            concrete.Content = new Dictionary<string, OpenApiMediaType>();
            return concrete.Content;
        }

        throw new InvalidOperationException(
            "Cannot add problem-response content to a response reference.");
    }

    private static JsonObject BuildExample(
        ProblemResponseExampleAttribute example)
    {
        var value = new JsonObject
        {
            ["type"] = $"https://httpstatuses.io/{example.StatusCode}",
            ["title"] = example.Title,
            ["status"] = example.StatusCode,
            ["code"] = example.Code
        };

        if (!string.IsNullOrWhiteSpace(example.Detail))
        {
            value["detail"] = example.Detail;
        }

        if (example.Fields.Length > 0)
        {
            var errors = new JsonObject();

            foreach (var field in example.Fields)
            {
                errors[field] = new JsonArray(
                    JsonValue.Create("The value is invalid."));
            }

            value["errors"] = errors;
        }

        return value;
    }
}
