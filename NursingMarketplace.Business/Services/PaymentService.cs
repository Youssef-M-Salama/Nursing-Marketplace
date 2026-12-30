using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class PaymentService(
    ApplicationDbContext db,
    IClock clock,
    IPaymentProviderRegistry providerRegistry,
    ISubscriptionService subscriptionService) : IPaymentService
{
    public async Task<PaymentCheckoutResponse> CreateBookingPaymentAsync(
        Guid clientUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId && b.ClientUserId == clientUserId)
            .Select(b => new
            {
                b.Id,
                b.ClientUserId,
                b.Price,
                b.Status
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw BookingNotFound();

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw BusinessException.Conflict(
                "BOOKING_NOT_PAYABLE",
                "A cancelled booking cannot be paid.");
        }

        var hasPaidPayment = await db.Payments
            .AnyAsync(
                p => p.BookingId == bookingId
                    && p.Status == PaymentStatus.Paid,
                cancellationToken);

        if (hasPaidPayment)
        {
            throw BusinessException.Conflict(
                "PAYMENT_ALREADY_PAID",
                "The booking has already been paid.");
        }

        var provider = providerRegistry.GetActive();

        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            Purpose = PaymentPurpose.Booking,
            BookingId = booking.Id,
            PayerUserId = clientUserId,
            Amount = Money.Round(booking.Price),
            Currency = providerRegistry.Currency,
            Provider = provider.Name,
            Status = PaymentStatus.Pending,
            CreatedAt = clock.UtcNow
        };

        var checkout = await provider.CreateCheckoutAsync(
            new PaymentCheckoutRequest(
                payment.Id,
                payment.PayerUserId,
                payment.Amount,
                payment.Currency,
                payment.Purpose),
            cancellationToken);

        payment.ProviderReference = checkout.ProviderReference;

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        return ToCheckoutResponse(payment, checkout.CheckoutUrl);
    }

    public async Task<SubscriptionCheckoutResponse> CreateSubscriptionCheckoutAsync(
        Guid nurseUserId,
        int planId,
        CancellationToken cancellationToken = default)
    {
        var subscription = await subscriptionService.SubscribeAsync(
            nurseUserId,
            planId,
            cancellationToken);

        var provider = providerRegistry.GetActive();

        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            Purpose = PaymentPurpose.Subscription,
            NurseSubscriptionId = subscription.Id,
            PayerUserId = nurseUserId,
            Amount = Money.Round(subscription.Price),
            Currency = providerRegistry.Currency,
            Provider = provider.Name,
            Status = PaymentStatus.Pending,
            CreatedAt = clock.UtcNow
        };

        var checkout = await provider.CreateCheckoutAsync(
            new PaymentCheckoutRequest(
                payment.Id,
                payment.PayerUserId,
                payment.Amount,
                payment.Currency,
                payment.Purpose),
            cancellationToken);

        payment.ProviderReference = checkout.ProviderReference;

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        return new SubscriptionCheckoutResponse
        {
            Subscription = subscription,
            Payment = ToCheckoutResponse(payment, checkout.CheckoutUrl)
        };
    }

    public async Task<PaymentWebhookResponse> ProcessWebhookAsync(
        string providerName,
        string payload,
        string? signature,
        CancellationToken cancellationToken = default)
    {
        var provider = providerRegistry.FindByName(providerName)
            ?? throw BusinessException.NotFound(
                "PAYMENT_PROVIDER_NOT_FOUND",
                "The payment provider was not found.");

        if (!provider.VerifyWebhookSignature(payload, signature))
        {
            throw new BusinessException(
                "INVALID_WEBHOOK_SIGNATURE",
                "The webhook signature is invalid.");
        }

        var webhookEvent = provider.ParseWebhook(payload)
            ?? throw new BusinessException(
                "INVALID_WEBHOOK_PAYLOAD",
                "The webhook payload is invalid.");

        var now = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var alreadyProcessed = await db.PaymentEvents
            .AnyAsync(
                e => e.Provider == provider.Name
                    && e.ProviderEventId == webhookEvent.ProviderEventId,
                cancellationToken);

        if (alreadyProcessed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return DuplicateResponse();
        }

        var paymentEvent = new PaymentEvent
        {
            Provider = provider.Name,
            ProviderEventId = webhookEvent.ProviderEventId,
            Payload = payload,
            CreatedAt = now
        };

        db.PaymentEvents.Add(paymentEvent);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return DuplicateResponse();
        }

        var payment = await db.Payments
            .SingleOrDefaultAsync(
                p => p.Provider == provider.Name
                    && p.ProviderReference == webhookEvent.ProviderReference,
                cancellationToken);

        if (payment is null)
        {
            paymentEvent.ProcessedAt = now;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new PaymentWebhookResponse
            {
                Processed = true,
                Message = "Webhook processed."
            };
        }

        paymentEvent.PaymentId = payment.Id;

        if (webhookEvent.Status == PaymentStatus.Paid
            && payment.Status is PaymentStatus.Pending or PaymentStatus.Failed)
        {
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = now;
            payment.UpdatedAt = now;

            if (payment.Purpose == PaymentPurpose.Subscription
                && payment.NurseSubscriptionId is { } subscriptionId)
            {
                await db.SaveChangesAsync(cancellationToken);
                await subscriptionService.ActivateAfterPaymentAsync(
                    subscriptionId,
                    cancellationToken);
            }
        }
        else if (webhookEvent.Status == PaymentStatus.Failed
            && payment.Status == PaymentStatus.Pending)
        {
            payment.Status = PaymentStatus.Failed;
            payment.UpdatedAt = now;
        }

        paymentEvent.ProcessedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new PaymentWebhookResponse
        {
            Processed = true,
            Message = "Webhook processed."
        };
    }

    public async Task<PagedResponse<PaymentResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        var query = db.Payments
            .AsNoTracking()
            .Where(p => p.PayerUserId == userId);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<PaymentResponse>
        {
            Items = items.Select(ToResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetForBookingAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new
            {
                b.ClientUserId,
                NurseUserId = b.NurseProfile.UserId
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw BookingNotFound();

        var isAdmin = string.Equals(
            role,
            AppRoles.Admin,
            StringComparison.OrdinalIgnoreCase);
        var isParty = booking.ClientUserId == userId
            || booking.NurseUserId == userId;

        if (!isAdmin && !isParty)
        {
            throw BookingNotFound();
        }

        var payments = await db.Payments
            .AsNoTracking()
            .Where(p => p.BookingId == bookingId)
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return payments.Select(ToResponse).ToList();
    }

    private static PaymentCheckoutResponse ToCheckoutResponse(
        Payment payment,
        string checkoutUrl)
        => new()
        {
            PaymentId = payment.Id,
            Purpose = payment.Purpose,
            BookingId = payment.BookingId,
            NurseSubscriptionId = payment.NurseSubscriptionId,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Provider = payment.Provider,
            ProviderReference = payment.ProviderReference,
            Status = payment.Status,
            CheckoutUrl = checkoutUrl,
            CreatedAt = payment.CreatedAt
        };

    private static PaymentResponse ToResponse(Payment payment)
        => new()
        {
            Id = payment.Id,
            Purpose = payment.Purpose,
            BookingId = payment.BookingId,
            NurseSubscriptionId = payment.NurseSubscriptionId,
            PayerUserId = payment.PayerUserId,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Provider = payment.Provider,
            ProviderReference = payment.ProviderReference,
            Status = payment.Status,
            PaidAt = payment.PaidAt,
            CreatedAt = payment.CreatedAt,
            UpdatedAt = payment.UpdatedAt
        };

    private static PaymentWebhookResponse DuplicateResponse()
        => new()
        {
            Processed = false,
            Message = "Webhook already processed."
        };

    private static BusinessException BookingNotFound()
        => BusinessException.NotFound(
            "BOOKING_NOT_FOUND",
            "The booking was not found.");
}
