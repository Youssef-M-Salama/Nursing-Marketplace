using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BusinessException ex)
        {
            await WriteProblemAsync(
                context,
                ex.StatusCode,
                ex.Code,
                ex.Message,
                ex.Errors);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected; no response can be written.
        }
        catch (BadHttpRequestException ex)
        {
            logger.LogWarning(ex, "Bad request for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            var (code, title) = ProblemResponseStatus.For(ex.StatusCode);

            await WriteProblemAsync(
                context,
                ex.StatusCode,
                code,
                title);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await WriteProblemAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "INTERNAL_ERROR",
                "An unexpected error occurred.");
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string code,
        string title,
        IDictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();

        await ProblemResponseWriter.WriteAsync(
            context,
            statusCode,
            code,
            title,
            errors,
            cancellationToken: context.RequestAborted);
    }
}
