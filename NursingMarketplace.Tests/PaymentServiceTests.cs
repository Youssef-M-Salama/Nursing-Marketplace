using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class PaymentServiceTests
{
    [Fact]
    public async Task BookingPayment_WebhookVerifiesSignatureAndProcessesOnce()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);

        var checkout = await PaymentTestHelpers.CreateBookingPaymentAsync(
            host,
            context.ClientId,
            context.Booking.Id);

        Assert.Equal(PaymentStatus.Pending, checkout.Status);
        Assert.Equal(PaymentPurpose.Booking, checkout.Purpose);
        Assert.Equal(450m, checkout.Amount);
        Assert.Equal("EGP", checkout.Currency);
        Assert.Equal("Fake", checkout.Provider);
        Assert.False(string.IsNullOrWhiteSpace(checkout.ProviderReference));
        Assert.Contains("checkout", checkout.CheckoutUrl);

        var payload = PaymentTestHelpers.BuildPayload(
            "event-1",
            checkout.ProviderReference!);

        var badSignature = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.SendWebhookAsync(
                host,
                payload,
                "not-a-valid-signature"));

        Assert.Equal("INVALID_WEBHOOK_SIGNATURE", badSignature.Code);
        Assert.Equal(400, badSignature.StatusCode);

        var afterBad = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(afterBad);
        Assert.Equal(PaymentStatus.Pending, afterBad!.Status);
        Assert.Equal(0u, await PaymentTestHelpers.CountPaymentEventsAsync(host));

        var processed = await PaymentTestHelpers.SendWebhookAsync(host, payload);
        Assert.True(processed.Processed);

        var paid = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(paid);
        Assert.Equal(PaymentStatus.Paid, paid!.Status);
        Assert.Equal(host.Clock.UtcNow, paid.PaidAt);
        Assert.Equal(1u, await PaymentTestHelpers.CountPaymentEventsAsync(host));

        var duplicate = await PaymentTestHelpers.SendWebhookAsync(host, payload);
        Assert.False(duplicate.Processed);

        var stillPaid = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(stillPaid);
        Assert.Equal(PaymentStatus.Paid, stillPaid!.Status);
        Assert.Equal(paid.PaidAt, stillPaid.PaidAt);
        Assert.Equal(1u, await PaymentTestHelpers.CountPaymentEventsAsync(host));
    }

    [Fact]
    public async Task Webhook_RejectsUnknownProviderAndInvalidPayload()
    {
        await using var host = await TestHost.CreateAsync();

        var unknownProvider = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.SendWebhookAsync(
                host,
                "{}",
                provider: "Missing"));

        Assert.Equal("PAYMENT_PROVIDER_NOT_FOUND", unknownProvider.Code);
        Assert.Equal(404, unknownProvider.StatusCode);

        var invalidPayload = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.SendWebhookAsync(host, "not-json"));

        Assert.Equal("INVALID_WEBHOOK_PAYLOAD", invalidPayload.Code);
        Assert.Equal(400, invalidPayload.StatusCode);

        var unknownPaymentPayload = PaymentTestHelpers.BuildPayload(
            "event-unknown",
            "missing-reference");
        var acknowledged = await PaymentTestHelpers.SendWebhookAsync(
            host,
            unknownPaymentPayload);

        Assert.True(acknowledged.Processed);
        Assert.Equal(1u, await PaymentTestHelpers.CountPaymentEventsAsync(host));
    }

    [Fact]
    public async Task BookingPayment_RejectsNonOwnerCancelledAndAlreadyPaid()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var outsiderId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var notOwner = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.CreateBookingPaymentAsync(
                host,
                outsiderId,
                context.Booking.Id));

        Assert.Equal("BOOKING_NOT_FOUND", notOwner.Code);
        Assert.Equal(404, notOwner.StatusCode);

        var cancelledContext = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.CancelAsync(
            host,
            cancelledContext.ClientId,
            AppRoles.Client,
            cancelledContext.Booking.Id);

        var cancelledPayment = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.CreateBookingPaymentAsync(
                host,
                cancelledContext.ClientId,
                cancelledContext.Booking.Id));

        Assert.Equal("BOOKING_NOT_PAYABLE", cancelledPayment.Code);
        Assert.Equal(409, cancelledPayment.StatusCode);

        await PaymentTestHelpers.PayBookingAsync(
            host,
            context.ClientId,
            context.Booking.Id);

        var alreadyPaid = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.CreateBookingPaymentAsync(
                host,
                context.ClientId,
                context.Booking.Id));

        Assert.Equal("PAYMENT_ALREADY_PAID", alreadyPaid.Code);
        Assert.Equal(409, alreadyPaid.StatusCode);
    }

    [Fact]
    public async Task PaymentHistory_IsScopedToPayerAndBookingParties()
    {
        await using var host = await TestHost.CreateAsync();
        var firstClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());
        var firstBooking = await BookingTestHelpers.CreateBookingAsync(
            host,
            firstClientId);
        var firstPayment = await PaymentTestHelpers.PayBookingAsync(
            host,
            firstClientId,
            firstBooking.Booking.Id);

        var secondClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());
        var secondBooking = await BookingTestHelpers.CreateBookingAsync(
            host,
            secondClientId);
        var secondPayment = await PaymentTestHelpers.PayBookingAsync(
            host,
            secondClientId,
            secondBooking.Booking.Id);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IPaymentService>();

            var firstHistory = await service.GetMineAsync(firstClientId, 1, 20);
            Assert.Equal(1, firstHistory.Total);
            Assert.Equal(firstPayment.PaymentId, firstHistory.Items[0].Id);

            var secondHistory = await service.GetMineAsync(secondClientId, 1, 20);
            Assert.Equal(1, secondHistory.Total);
            Assert.Equal(secondPayment.PaymentId, secondHistory.Items[0].Id);

            var clientBookingPayments = await service.GetForBookingAsync(
                firstClientId,
                AppRoles.Client,
                firstBooking.Booking.Id);
            Assert.Single(clientBookingPayments);
            Assert.Equal(firstPayment.PaymentId, clientBookingPayments[0].Id);

            var nurseBookingPayments = await service.GetForBookingAsync(
                firstBooking.Nurse.UserId,
                AppRoles.Nurse,
                firstBooking.Booking.Id);
            Assert.Single(nurseBookingPayments);

            var adminBookingPayments = await service.GetForBookingAsync(
                secondClientId,
                AppRoles.Admin,
                firstBooking.Booking.Id);
            Assert.Single(adminBookingPayments);

            var forbidden = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetForBookingAsync(
                    secondClientId,
                    AppRoles.Client,
                    firstBooking.Booking.Id));

            Assert.Equal("BOOKING_NOT_FOUND", forbidden.Code);
        }
    }

    [Fact]
    public async Task SubscriptionPayment_WebhookActivatesSubscription()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);
        var monthly = await SubscriptionTestHelpers.GetPlanAsync(
            host,
            "Monthly");

        var checkout = await PaymentTestHelpers.CreateSubscriptionCheckoutAsync(
            host,
            nurse.UserId,
            monthly.Id);

        Assert.Equal(PaymentStatus.Pending, checkout.Payment.Status);
        Assert.Equal(PaymentPurpose.Subscription, checkout.Payment.Purpose);
        Assert.Equal(monthly.Price, checkout.Payment.Amount);
        Assert.Equal(checkout.Subscription.Id, checkout.Payment.NurseSubscriptionId);
        Assert.Equal(
            SubscriptionStatus.PendingPayment,
            checkout.Subscription.Status);

        var payload = PaymentTestHelpers.BuildPayload(
            "subscription-event-1",
            checkout.Payment.ProviderReference!);
        var result = await PaymentTestHelpers.SendWebhookAsync(host, payload);
        Assert.True(result.Processed);

        var payment = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.Payment.PaymentId);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Paid, payment!.Status);

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var subscription = await db.NurseSubscriptions
            .AsNoTracking()
            .SingleAsync(s => s.Id == checkout.Subscription.Id);

        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.Equal(host.Clock.UtcNow, subscription.StartsAt);
        Assert.Equal(host.Clock.UtcNow.AddDays(30), subscription.EndsAt);
    }

    [Fact]
    public async Task Refund_ValidatesLimitAndUpdatesStatus()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var checkout = await PaymentTestHelpers.PayBookingAsync(
            host,
            context.ClientId,
            context.Booking.Id);
        var actorId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var validation = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.RefundAsync(
                host,
                checkout.PaymentId,
                0m,
                " ",
                actorId));

        Assert.Equal("VALIDATION_ERROR", validation.Code);
        Assert.NotNull(validation.Errors);
        Assert.Contains("amount", validation.Errors!.Keys);
        Assert.Contains("reason", validation.Errors.Keys);

        var overLimit = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.RefundAsync(
                host,
                checkout.PaymentId,
                500m,
                "Too much",
                actorId));

        Assert.Equal("REFUND_EXCEEDS_PAID_AMOUNT", overLimit.Code);
        Assert.Equal(409, overLimit.StatusCode);

        var partial = await PaymentTestHelpers.RefundAsync(
            host,
            checkout.PaymentId,
            100m,
            "Partial refund",
            actorId);

        Assert.Equal(RefundStatus.Completed, partial.Status);
        Assert.Equal(100m, partial.Amount);
        Assert.Equal(actorId, partial.CreatedByUserId);
        Assert.False(string.IsNullOrWhiteSpace(partial.ProviderReference));

        var afterPartial = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(afterPartial);
        Assert.Equal(PaymentStatus.PartiallyRefunded, afterPartial!.Status);

        var overRemaining = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.RefundAsync(
                host,
                checkout.PaymentId,
                400m,
                "Too much again",
                actorId));

        Assert.Equal("REFUND_EXCEEDS_PAID_AMOUNT", overRemaining.Code);

        var full = await PaymentTestHelpers.RefundAsync(
            host,
            checkout.PaymentId,
            350m,
            "Remaining refund",
            actorId);

        Assert.Equal(RefundStatus.Completed, full.Status);

        var afterFull = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(afterFull);
        Assert.Equal(PaymentStatus.Refunded, afterFull!.Status);
        Assert.Equal(2, afterFull.Refunds.Count);
        Assert.Equal(450m, afterFull.Refunds.Sum(r => r.Amount));

        var notRefundable = await Assert.ThrowsAsync<BusinessException>(
            () => PaymentTestHelpers.RefundAsync(
                host,
                checkout.PaymentId,
                1m,
                "Already refunded",
                actorId));

        Assert.Equal("PAYMENT_NOT_REFUNDABLE", notRefundable.Code);

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var audits = await db.AuditLogs
            .CountAsync(log => log.Action == "Admin.PaymentRefunded"
                && log.ActorUserId == actorId);

        Assert.Equal(2, audits);
    }

    [Fact]
    public async Task Cancel_WithinFreeWindowAutoRefundsPaidBooking()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var checkout = await PaymentTestHelpers.PayBookingAsync(
            host,
            context.ClientId,
            context.Booking.Id);

        await BookingTestHelpers.CancelAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id,
            "Change of plans.");

        var payment = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Refunded, payment!.Status);
        Assert.Single(payment.Refunds);
        Assert.Equal(450m, payment.Refunds.Single().Amount);
        Assert.Null(payment.Refunds.Single().CreatedByUserId);
        Assert.Equal(RefundStatus.Completed, payment.Refunds.Single().Status);

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var audit = await db.AuditLogs.SingleAsync(
            log => log.Action == "Payment.RefundedAutomatically"
                && log.EntityId == payment.Id);

        Assert.Null(audit.ActorUserId);
    }

    [Fact]
    public async Task Cancel_OutsideFreeWindowDoesNotAutoRefund()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(
            host,
            startAt: host.Clock.UtcNow.AddHours(10));
        var checkout = await PaymentTestHelpers.PayBookingAsync(
            host,
            context.ClientId,
            context.Booking.Id);

        await BookingTestHelpers.CancelAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id,
            "Late cancellation.");

        var payment = await PaymentTestHelpers.GetPaymentAsync(
            host,
            checkout.PaymentId);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Paid, payment!.Status);
        Assert.Empty(payment.Refunds);
    }

    [Fact]
    public async Task CompletedBooking_CreatesSingleSettlementWithCommission()
    {
        await using var host = await TestHost.CreateAsync();
        var actorId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using (var scope = host.CreateScope())
        {
            var settings = scope.ServiceProvider
                .GetRequiredService<IAdminSettingsService>();

            await settings.UpdateAsync(
                new UpdateAdminSettingsRequest { CommissionPercent = 10m },
                actorId,
                "127.0.0.1");
        }

        var context = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);
        await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id);

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            var settlement = await db.Settlements
                .AsNoTracking()
                .SingleAsync(s => s.BookingId == context.Booking.Id);

            Assert.Equal(450m, settlement.GrossAmount);
            Assert.Equal(10m, settlement.CommissionPercent);
            Assert.Equal(45m, settlement.CommissionAmount);
            Assert.Equal(405m, settlement.NetAmount);
            Assert.Equal(SettlementStatus.Pending, settlement.Status);
        }

        using (var scope = host.CreateScope())
        {
            var settlements = scope.ServiceProvider
                .GetRequiredService<ISettlementService>();
            await settlements.EnsureForBookingAsync(context.Booking.Id);
        }

        using (var verifyScope = host.CreateScope())
        {
            var db = verifyScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            Assert.Equal(
                1,
                await db.Settlements.CountAsync(
                    s => s.BookingId == context.Booking.Id));
        }
    }

    [Fact]
    public async Task AutoConfirmCompletedBooking_CreatesSettlement()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);

        host.Clock.Set(
            context.Booking.EndAt.AddHours(24).AddMinutes(1));

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider
                .GetRequiredService<IBookingService>();
            Assert.Equal(1, await bookings.AutoConfirmDueAsync());
        }

        using var verifyScope = host.CreateScope();
        var db = verifyScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var settlement = await db.Settlements
            .AsNoTracking()
            .SingleAsync(s => s.BookingId == context.Booking.Id);

        Assert.Equal(450m, settlement.GrossAmount);
        Assert.Equal(450m, settlement.NetAmount);
        Assert.Equal(SettlementStatus.Pending, settlement.Status);
    }

    [Fact]
    public async Task Settlements_AdminListAndMarkPaid()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);
        await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id);
        var adminId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ISettlementService>();

            var pending = await service.GetAsync(
                SettlementStatus.Pending,
                1,
                20);
            Assert.Equal(1, pending.Total);
            var settlement = pending.Items[0];
            Assert.Equal(context.Nurse.ProfileId, settlement.NurseProfileId);
            Assert.Equal("Test Nurse", settlement.NurseFullName);
            Assert.Equal(450m, settlement.NetAmount);

            var validation = await Assert.ThrowsAsync<BusinessException>(
                () => service.MarkPaidAsync(
                    settlement.Id,
                    new MarkSettlementPaidRequest { PayoutReference = " " },
                    adminId,
                    "127.0.0.1"));

            Assert.Equal("VALIDATION_ERROR", validation.Code);
            Assert.Contains("payoutReference", validation.Errors!.Keys);

            var missing = await Assert.ThrowsAsync<BusinessException>(
                () => service.MarkPaidAsync(
                    Guid.CreateVersion7(),
                    new MarkSettlementPaidRequest
                    {
                        PayoutReference = "PAYOUT-1"
                    },
                    adminId,
                    "127.0.0.1"));

            Assert.Equal("SETTLEMENT_NOT_FOUND", missing.Code);

            var paid = await service.MarkPaidAsync(
                settlement.Id,
                new MarkSettlementPaidRequest
                {
                    PayoutReference = "PAYOUT-1"
                },
                adminId,
                "127.0.0.1");

            Assert.Equal(SettlementStatus.Paid, paid.Status);
            Assert.Equal(host.Clock.UtcNow, paid.PaidAt);
            Assert.Equal("PAYOUT-1", paid.PayoutReference);

            var again = await Assert.ThrowsAsync<BusinessException>(
                () => service.MarkPaidAsync(
                    settlement.Id,
                    new MarkSettlementPaidRequest
                    {
                        PayoutReference = "PAYOUT-2"
                    },
                    adminId,
                    "127.0.0.1"));

            Assert.Equal("SETTLEMENT_ALREADY_PAID", again.Code);

            var invalidStatus = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetAsync((SettlementStatus)999, 1, 20));

            Assert.Equal("VALIDATION_ERROR", invalidStatus.Code);
            Assert.Contains("status", invalidStatus.Errors!.Keys);

            var noPending = await service.GetAsync(
                SettlementStatus.Pending,
                1,
                20);
            Assert.Equal(0, noPending.Total);
        }

        using var auditScope = host.CreateScope();
        var db = auditScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var audit = await db.AuditLogs.SingleAsync(
            log => log.Action == "Admin.SettlementMarkedPaid"
                && log.ActorUserId == adminId);

        Assert.Contains("PAYOUT-1", audit.Details);
    }

    [Fact]
    public async Task AdminSettings_GetDefaultsUpdateAndValidate()
    {
        await using var host = await TestHost.CreateAsync();
        var actorId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<IAdminSettingsService>();

        var defaults = await service.GetAsync();
        Assert.Equal(0m, defaults.CommissionPercent);
        Assert.Equal(2, defaults.RequestExpiryHoursBeforeStart);
        Assert.Equal(24, defaults.BookingAutoConfirmHours);
        Assert.Equal(24, defaults.BookingFreeCancelHours);
        Assert.Equal(7, defaults.ChatReadOnlyAfterDays);
        Assert.Equal("Africa/Cairo", defaults.QuotaTimeZone);
        Assert.False(defaults.QuotaRefundOnWithdraw);

        var invalid = await Assert.ThrowsAsync<BusinessException>(
            () => service.UpdateAsync(
                new UpdateAdminSettingsRequest
                {
                    CommissionPercent = 101m,
                    RequestExpiryHoursBeforeStart = -1,
                    BookingAutoConfirmHours = 0,
                    BookingFreeCancelHours = -1,
                    ChatReadOnlyAfterDays = 0,
                    QuotaTimeZone = "Not/AZone"
                },
                actorId,
                "127.0.0.1"));

        Assert.Equal("VALIDATION_ERROR", invalid.Code);
        Assert.NotNull(invalid.Errors);
        Assert.Contains("commissionPercent", invalid.Errors!.Keys);
        Assert.Contains("requestExpiryHoursBeforeStart", invalid.Errors.Keys);
        Assert.Contains("bookingAutoConfirmHours", invalid.Errors.Keys);
        Assert.Contains("bookingFreeCancelHours", invalid.Errors.Keys);
        Assert.Contains("chatReadOnlyAfterDays", invalid.Errors.Keys);
        Assert.Contains("quotaTimeZone", invalid.Errors.Keys);

        var updated = await service.UpdateAsync(
            new UpdateAdminSettingsRequest
            {
                CommissionPercent = 12.5m,
                BookingFreeCancelHours = 48,
                ChatReadOnlyAfterDays = 14,
                QuotaRefundOnWithdraw = true
            },
            actorId,
            "127.0.0.1");

        Assert.Equal(12.5m, updated.CommissionPercent);
        Assert.Equal(48, updated.BookingFreeCancelHours);
        Assert.Equal(14, updated.ChatReadOnlyAfterDays);
        Assert.True(updated.QuotaRefundOnWithdraw);

        using var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var audit = await db.AuditLogs.SingleAsync(
            log => log.Action == "Admin.SettingsUpdated"
                && log.ActorUserId == actorId);
        Assert.NotNull(audit.Details);
    }
}
