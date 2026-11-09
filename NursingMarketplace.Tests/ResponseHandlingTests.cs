using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NursingMarketplace.Api.Middleware;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class ResponseHandlingTests
{
    [Fact]
    public async Task ExceptionMiddleware_WritesProblemJson_ForBusinessException()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new BusinessException(
                "OTP_INVALID",
                "The verification code is incorrect."),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(
            ProblemResponseWriter.ContentType,
            context.Response.ContentType);

        const string expectedCode = "OTP_INVALID";
        Assert.Equal(expectedCode, await ReadCodeAsync(context));
    }

    [Fact]
    public async Task ExceptionMiddleware_WritesInternalError_ForUnhandledException()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("boom"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);
        Assert.Equal(
            ProblemResponseWriter.ContentType,
            context.Response.ContentType);

        const string expectedCode = "INTERNAL_ERROR";
        Assert.Equal(expectedCode, await ReadCodeAsync(context));
    }

    [Fact]
    public async Task ExceptionMiddleware_PreservesBadHttpRequestStatus()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new BadHttpRequestException(
                "Request body too large.",
                StatusCodes.Status413PayloadTooLarge),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status413PayloadTooLarge,
            context.Response.StatusCode);
        Assert.Equal(
            ProblemResponseWriter.ContentType,
            context.Response.ContentType);

        const string expectedCode = "PAYLOAD_TOO_LARGE";
        Assert.Equal(expectedCode, await ReadCodeAsync(context));
    }

    [Fact]
    public async Task StatusCodePages_WritesProblemJson_ForUnmatchedRoute()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .BuildServiceProvider();

        var app = new ApplicationBuilder(services);
        app.UseStatusCodeProblemResponses();
        app.Run(context =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext
        {
            RequestServices = services
        };
        context.Response.Body = new MemoryStream();

        await app.Build()(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.Equal(
            ProblemResponseWriter.ContentType,
            context.Response.ContentType);

        const string expectedCode = "NOT_FOUND";
        Assert.Equal(expectedCode, await ReadCodeAsync(context));
    }

    [Fact]
    public async Task UnauthorizedResult_WritesProblemJson()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var actionContext = new ActionContext(
            context,
            new RouteData(),
            new ActionDescriptor());

        await ProblemResults.Unauthorized().ExecuteResultAsync(actionContext);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal("Bearer", context.Response.Headers.WWWAuthenticate.ToString());
        Assert.Equal(
            ProblemResponseWriter.ContentType,
            context.Response.ContentType);

        const string expectedCode = "UNAUTHORIZED";
        Assert.Equal(expectedCode, await ReadCodeAsync(context));
    }

    private static async Task<string?> ReadCodeAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(
            context.Response.Body);

        return document.RootElement.GetProperty("code").GetString();
    }
}
