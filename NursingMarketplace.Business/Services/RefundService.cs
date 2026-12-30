using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class RefundService(
    ApplicationDbContext db,
    IClock clock,
    IAuditService auditService,
    IPaymentProviderRegistry providerRegistry) : IRefundService
{
    public async Task<RefundResponse> RefundAsync(
        Guid paymentId,
        RefundPaymentRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var amount = ValidateRequest(request);

        var payment = await db.Payments
            .Include(p => p.Refunds)
            .SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw BusinessException.NotFound(
                "PAYMENT_NOT_FOUND",
                "The payment was not found.");

        var refunded = await GetRefundedAsync(payment, cancellationToken);

        ValidateRefundable(payment, amount, refunded);

        var refund = await CreateRefundAsync(
            payment,
            amount,
            request.Reason!.Trim(),
            actorUserId,
            cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        db.Refunds.Add(refund);
        payment.Status = refunded + amount >= payment.Amount
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;
        payment.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.PaymentRefunded",
            nameof(Payment),
            payment.Id,
            new
            {
                PaymentId = payment.Id,
                RefundId = refund.Id,
                refund.Amount,
                payment.Status
            },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToResponse(refund);
    }

    public async Task<RefundResponse?> RefundForCancellationAsync(
        Guid bookingId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var payment = await db.Payments
            .Include(p => p.Refunds)
            .Where(p => p.BookingId == bookingId
                && (p.Status == PaymentStatus.Paid
                    || p.Status == PaymentStatus.PartiallyRefunded))
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (payment is null)
        {
            return null;
        }

        var refunded = await GetRefundedAsync(payment, cancellationToken);
        var amount = Money.Round(payment.Amount - refunded);

        if (amount <= 0)
        {
            return null;
        }

        var refund = await CreateRefundAsync(
            payment,
            amount,
            reason,
            null,
            cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        db.Refunds.Add(refund);
        payment.Status = PaymentStatus.Refunded;
        payment.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            null,
            "Payment.RefundedAutomatically",
            nameof(Payment),
            payment.Id,
            new
            {
                PaymentId = payment.Id,
                RefundId = refund.Id,
                refund.Amount,
                payment.Status
            },
            cancellationToken: cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToResponse(refund);
    }

    private async Task<Refund> CreateRefundAsync(
        Payment payment,
        decimal amount,
        string reason,
        Guid? actorUserId,
        CancellationToken cancellationToken)
    {
        var provider = providerRegistry.FindByName(payment.Provider)
            ?? throw BusinessException.Conflict(
                "PAYMENT_PROVIDER_NOT_CONFIGURED",
                "The payment provider is not available.");

        var transactionReference = await db.PaymentEvents
            .AsNoTracking()
            .Where(e => e.PaymentId == payment.Id)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => e.ProviderEventId)
            .FirstOrDefaultAsync(cancellationToken);

        var refundId = Guid.CreateVersion7();
        var result = await provider.RefundAsync(
            new PaymentRefundRequest(
                refundId,
                payment.Id,
                payment.ProviderReference ?? string.Empty,
                transactionReference,
                amount,
                payment.Currency),
            cancellationToken);

        if (!result.Succeeded)
        {
            throw BusinessException.Conflict(
                "REFUND_FAILED",
                "The payment provider could not complete the refund.");
        }

        return new Refund
        {
            Id = refundId,
            PaymentId = payment.Id,
            Amount = amount,
            Reason = reason,
            Status = RefundStatus.Completed,
            ProviderReference = result.ProviderReference,
            CreatedByUserId = actorUserId,
            CreatedAt = clock.UtcNow
        };
    }

    private async Task<decimal> GetRefundedAsync(
        Payment payment,
        CancellationToken cancellationToken)
    {
        var refunded = payment.Refunds
            .Where(r => r.Status == RefundStatus.Completed)
            .Sum(r => r.Amount);

        if (payment.Refunds.Count > 0)
        {
            return Money.Round(refunded);
        }

        var stored = await db.Refunds
            .AsNoTracking()
            .Where(r => r.PaymentId == payment.Id
                && r.Status == RefundStatus.Completed)
            .SumAsync(r => (decimal?)r.Amount ?? 0m, cancellationToken);

        return Money.Round(stored);
    }

    private static void ValidateRefundable(
        Payment payment,
        decimal amount,
        decimal refunded)
    {
        if (payment.Status is not (PaymentStatus.Paid
            or PaymentStatus.PartiallyRefunded))
        {
            throw BusinessException.Conflict(
                "PAYMENT_NOT_REFUNDABLE",
                "Only paid payments can be refunded.");
        }

        if (amount <= 0 || amount > Money.Round(payment.Amount - refunded))
        {
            throw BusinessException.Conflict(
                "REFUND_EXCEEDS_PAID_AMOUNT",
                "The refund amount exceeds the remaining paid amount.");
        }
    }

    private static decimal ValidateRequest(RefundPaymentRequest request)
    {
        var errors = new ValidationCollector();
        var amount = Money.Round(request.Amount);

        if (amount <= 0)
        {
            errors.Add("amount", "Refund amount must be greater than zero.");
        }

        var reason = request.Reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason))
        {
            errors.Add("reason", "A refund reason is required.");
        }
        else if (reason.Length > 500)
        {
            errors.Add(
                "reason",
                "The refund reason must not exceed 500 characters.");
        }

        errors.ThrowIfAny();

        return amount;
    }

    private static RefundResponse ToResponse(Refund refund)
        => new()
        {
            Id = refund.Id,
            PaymentId = refund.PaymentId,
            Amount = refund.Amount,
            Reason = refund.Reason,
            Status = refund.Status,
            ProviderReference = refund.ProviderReference,
            CreatedByUserId = refund.CreatedByUserId,
            CreatedAt = refund.CreatedAt
        };
}
