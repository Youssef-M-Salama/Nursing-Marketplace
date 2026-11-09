using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Middleware;

namespace NursingMarketplace.Api.Validation;

public sealed class ProblemResponseResult(
    int statusCode,
    string code,
    string title,
    IDictionary<string, string[]>? errors = null,
    string? detail = null) : IActionResult
{
    public Task ExecuteResultAsync(ActionContext context)
        => ProblemResponseWriter.WriteAsync(
            context.HttpContext,
            statusCode,
            code,
            title,
            errors,
            detail,
            context.HttpContext.RequestAborted);
}
