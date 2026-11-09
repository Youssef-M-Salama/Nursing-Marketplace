using Microsoft.AspNetCore.Authentication.JwtBearer;
using NursingMarketplace.Api.Middleware;

namespace NursingMarketplace.Api.Authentication;

public sealed class ProblemDetailsJwtBearerEvents : JwtBearerEvents
{
    public override async Task Challenge(JwtBearerChallengeContext context)
    {
        context.HandleResponse();

        await ProblemResponseWriter.WriteAsync(
            context.HttpContext,
            StatusCodes.Status401Unauthorized,
            "UNAUTHORIZED",
            "Unauthorized",
            cancellationToken: context.HttpContext.RequestAborted);
    }

    public override async Task Forbidden(ForbiddenContext context)
    {
        await ProblemResponseWriter.WriteAsync(
            context.HttpContext,
            StatusCodes.Status403Forbidden,
            "FORBIDDEN",
            "Forbidden",
            cancellationToken: context.HttpContext.RequestAborted);
    }
}
