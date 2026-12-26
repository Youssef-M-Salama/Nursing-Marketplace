using System.Reflection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using NursingMarketplace.Api.Authentication;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Api.Hubs;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class ChatAuthorizationTests
{
    [Fact]
    public void ChatController_RequiresAuthenticationAndPartyRoles()
    {
        Assert.NotNull(
            typeof(ChatController).GetCustomAttribute<AuthorizeAttribute>());

        AssertRoles(
            nameof(ChatController.GetMessages),
            AppRoles.Client,
            AppRoles.Nurse);
        AssertRoles(
            nameof(ChatController.SendMessage),
            AppRoles.Client,
            AppRoles.Nurse);
        AssertRoles(
            nameof(ChatController.MarkRead),
            AppRoles.Client,
            AppRoles.Nurse);
    }

    [Fact]
    public void NotificationsController_RequiresAuthentication()
    {
        Assert.NotNull(
            typeof(NotificationsController)
                .GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void Hubs_RequireAuthentication()
    {
        Assert.NotNull(
            typeof(ChatHub).GetCustomAttribute<AuthorizeAttribute>());
        Assert.NotNull(
            typeof(NotificationHub).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void ChatAndNotificationActions_DocumentPerOperationErrorCodes()
    {
        AssertExampleCodes(
            typeof(ChatController),
            nameof(ChatController.GetMessages),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "CHAT_FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "MESSAGE_NOT_FOUND");

        AssertExampleCodes(
            typeof(ChatController),
            nameof(ChatController.SendMessage),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "CHAT_FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "CHAT_READ_ONLY");

        AssertExampleCodes(
            typeof(ChatController),
            nameof(ChatController.MarkRead),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "CHAT_FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "MESSAGE_NOT_FOUND");

        AssertExampleCodes(
            typeof(NotificationsController),
            nameof(NotificationsController.MarkRead),
            "UNAUTHORIZED",
            "NOTIFICATION_NOT_FOUND");
    }

    [Fact]
    public async Task JwtBearerEvents_ReadsAccessTokenFromHubQueryString()
    {
        var events = new ProblemDetailsJwtBearerEvents();
        var hubContext = CreateMessageContext(
            "/hubs/chat",
            "?access_token=hub-token");

        await events.MessageReceived(hubContext);

        Assert.Equal("hub-token", hubContext.Token);

        var apiContext = CreateMessageContext(
            "/api/v1/bookings",
            "?access_token=hub-token");

        await events.MessageReceived(apiContext);

        Assert.Null(apiContext.Token);
    }

    private static void AssertRoles(string actionName, params string[] expectedRoles)
    {
        var attribute = typeof(ChatController)
            .GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        var roles = (attribute.Roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries)
            .ToList();

        foreach (var role in expectedRoles)
        {
            Assert.Contains(role, roles);
        }

        Assert.Equal(expectedRoles.Length, roles.Count);
    }

    private static void AssertExampleCodes(
        Type controller,
        string actionName,
        params string[] expectedCodes)
    {
        var examples = controller
            .GetMethod(actionName)!
            .GetCustomAttributes<ProblemResponseExampleAttribute>()
            .Select(attribute => attribute.Code)
            .ToList();

        foreach (var code in expectedCodes)
        {
            Assert.Contains(code, examples);
        }
    }

    private static MessageReceivedContext CreateMessageContext(
        string path,
        string queryString)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = path;
        httpContext.Request.QueryString = new QueryString(queryString);

        var scheme = new AuthenticationScheme(
            JwtBearerDefaults.AuthenticationScheme,
            JwtBearerDefaults.AuthenticationScheme,
            typeof(JwtBearerHandler));

        return new MessageReceivedContext(
            httpContext,
            scheme,
            new JwtBearerOptions());
    }
}
