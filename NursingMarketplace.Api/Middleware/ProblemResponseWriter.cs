using NursingMarketplace.Business.Dtos.Common;

namespace NursingMarketplace.Api.Middleware;

public static class ProblemResponseWriter
{
    public const string ContentType = "application/problem+json";

    public static Task WriteAsync(
        HttpContext context,
        int statusCode,
        string code,
        string title,
        IDictionary<string, string[]>? errors = null,
        string? detail = null,
        CancellationToken cancellationToken = default)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.StatusCode = statusCode;

        if (statusCode == StatusCodes.Status401Unauthorized)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
        }

        return context.Response.WriteAsJsonAsync(
            new ProblemResponse
            {
                Type = $"https://httpstatuses.io/{statusCode}",
                Title = title,
                Status = statusCode,
                Code = code,
                Detail = detail,
                Errors = errors
            },
            options: null,
            contentType: ContentType,
            cancellationToken: cancellationToken);
    }
}
