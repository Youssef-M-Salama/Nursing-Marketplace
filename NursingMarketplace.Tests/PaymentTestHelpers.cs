using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class PaymentTestHelpers
{
    public static string SignPayload(string payload)
    {
        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(TestHost.PaymentWebhookSecret),
            Encoding.UTF8.GetBytes(payload));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string BuildPayload(
        string eventId,
        string providerReference,
        string status = "Paid")
        => JsonSerializer.Serialize(new
        {
            eventId,
            providerReference,
            status
        });

    public static async Task<PaymentCheckoutResponse> CreateBookingPaymentAsync(
        TestHost host,
        Guid clientUserId,
        Guid bookingId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPaymentService>();

        return await service.CreateBookingPaymentAsync(clientUserId, bookingId);
    }

    public static async Task<SubscriptionCheckoutResponse> CreateSubscriptionCheckoutAsync(
        TestHost host,
        Guid nurseUserId,
        int planId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPaymentService>();

        return await service.CreateSubscriptionCheckoutAsync(nurseUserId, planId);
    }

    public static async Task<PaymentWebhookResponse> SendWebhookAsync(
        TestHost host,
        string payload,
        string? signature = null,
        string provider = "Fake")
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPaymentService>();

        return await service.ProcessWebhookAsync(
            provider,
            payload,
            signature ?? SignPayload(payload));
    }

    public static async Task<PaymentCheckoutResponse> PayBookingAsync(
        TestHost host,
        Guid clientUserId,
        Guid bookingId,
        string? eventId = null)
    {
        var checkout = await CreateBookingPaymentAsync(
            host,
            clientUserId,
            bookingId);

        var payload = BuildPayload(
            eventId ?? Guid.CreateVersion7().ToString("N"),
            checkout.ProviderReference!);

        var result = await SendWebhookAsync(host, payload);
        Assert.True(result.Processed);

        return checkout;
    }

    public static async Task<RefundResponse> RefundAsync(
        TestHost host,
        Guid paymentId,
        decimal amount,
        string? reason,
        Guid actorUserId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IRefundService>();

        return await service.RefundAsync(
            paymentId,
            new RefundPaymentRequest
            {
                Amount = amount,
                Reason = reason
            },
            actorUserId,
            "127.0.0.1");
    }

    public static async Task<Payment?> GetPaymentAsync(
        TestHost host,
        Guid paymentId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Payments
            .AsNoTracking()
            .Include(p => p.Refunds)
            .SingleOrDefaultAsync(p => p.Id == paymentId);
    }

    public static async Task<uint> CountPaymentEventsAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return (uint)await db.PaymentEvents.CountAsync();
    }
}
