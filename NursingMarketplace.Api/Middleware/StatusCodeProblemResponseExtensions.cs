using Microsoft.AspNetCore.Diagnostics;

namespace NursingMarketplace.Api.Middleware;

public static class StatusCodeProblemResponseExtensions
{
    public static IApplicationBuilder UseStatusCodeProblemResponses(
        this IApplicationBuilder app)
        => app.UseStatusCodePages(WriteProblemAsync);

    private static Task WriteProblemAsync(StatusCodeContext context)
    {
        var statusCode = context.HttpContext.Response.StatusCode;
        var (code, title) = ProblemResponseStatus.For(statusCode);

        return ProblemResponseWriter.WriteAsync(
            context.HttpContext,
            statusCode,
            code,
            title);
    }
}
