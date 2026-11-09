using Microsoft.AspNetCore.RateLimiting;
using NursingMarketplace.Api.Middleware;

namespace NursingMarketplace.Api.RateLimiting;

public static class RateLimitProblemDetailsHandler
{
    public static async ValueTask HandleAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken)
    {
        await ProblemResponseWriter.WriteAsync(
            context.HttpContext,
            StatusCodes.Status429TooManyRequests,
            "RATE_LIMITED",
            "Too many requests.",
            cancellationToken: cancellationToken);
    }
}
