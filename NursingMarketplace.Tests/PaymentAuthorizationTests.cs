using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class PaymentAuthorizationTests
{
    [Fact]
    public void PaymentControllers_ExposeExpectedAuthorizationMetadata()
    {
        Assert.NotNull(
            typeof(PaymentsController).GetCustomAttribute<AuthorizeAttribute>());
        Assert.NotNull(
            typeof(WebhooksController).GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(
            typeof(WebhooksController).GetCustomAttribute<AuthorizeAttribute>());

        AssertRequireAdmin(typeof(AdminPaymentsController));
        AssertRequireAdmin(typeof(AdminSettlementsController));
        AssertRequireAdmin(typeof(AdminSettingsController));

        AssertRoles(
            typeof(PaymentsController),
            nameof(PaymentsController.CreateBookingPayment),
            AppRoles.Client);
    }

    [Fact]
    public void PaymentControllers_DocumentExpectedErrorCodes()
    {
        AssertExampleCodes(
            typeof(PaymentsController),
            nameof(PaymentsController.CreateBookingPayment),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "BOOKING_NOT_PAYABLE",
            "PAYMENT_ALREADY_PAID",
            "PAYMENT_PROVIDER_NOT_CONFIGURED",
            "PAYMENT_PROVIDER_ERROR");

        AssertExampleCodes(
            typeof(PaymentsController),
            nameof(PaymentsController.GetMine),
            "UNAUTHORIZED");

        AssertExampleCodes(
            typeof(PaymentsController),
            nameof(PaymentsController.GetForBooking),
            "UNAUTHORIZED",
            "BOOKING_NOT_FOUND");

        AssertExampleCodes(
            typeof(WebhooksController),
            nameof(WebhooksController.Receive),
            "INVALID_WEBHOOK_SIGNATURE",
            "INVALID_WEBHOOK_PAYLOAD",
            "PAYMENT_PROVIDER_NOT_FOUND");

        AssertExampleCodes(
            typeof(AdminPaymentsController),
            nameof(AdminPaymentsController.Refund),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "PAYMENT_NOT_FOUND",
            "PAYMENT_NOT_REFUNDABLE",
            "REFUND_EXCEEDS_PAID_AMOUNT",
            "REFUND_FAILED",
            "PAYMENT_PROVIDER_NOT_CONFIGURED",
            "PAYMENT_PROVIDER_ERROR");

        AssertExampleCodes(
            typeof(AdminSettlementsController),
            nameof(AdminSettlementsController.Get),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN");

        AssertExampleCodes(
            typeof(AdminSettlementsController),
            nameof(AdminSettlementsController.MarkPaid),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "SETTLEMENT_NOT_FOUND",
            "SETTLEMENT_ALREADY_PAID");

        AssertExampleCodes(
            typeof(AdminSettingsController),
            nameof(AdminSettingsController.Get),
            "UNAUTHORIZED",
            "FORBIDDEN");

        AssertExampleCodes(
            typeof(AdminSettingsController),
            nameof(AdminSettingsController.Update),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN");

        AssertExampleCodes(
            typeof(SubscriptionsController),
            nameof(SubscriptionsController.Subscribe),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "PLAN_NOT_FOUND",
            "PLAN_INACTIVE",
            "PLAN_IS_FREE",
            "PAYMENT_PROVIDER_NOT_CONFIGURED",
            "PAYMENT_PROVIDER_ERROR");
    }

    private static void AssertRequireAdmin(Type controller)
    {
        var attribute = controller.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.RequireAdmin, attribute!.Policy);
    }

    private static void AssertRoles(
        Type controller,
        string actionName,
        params string[] expectedRoles)
    {
        var attribute = controller
            .GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        var roles = (attribute!.Roles ?? string.Empty)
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
}
