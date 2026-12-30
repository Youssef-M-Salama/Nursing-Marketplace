using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Payment;

/// <summary>
/// Payment checkout details returned after creating a pending payment.
/// </summary>
public sealed class PaymentCheckoutResponse
{
    /// <summary>
    /// Payment identifier.
    /// </summary>
    public Guid PaymentId { get; init; }

    /// <summary>
    /// Payment purpose.
    /// </summary>
    public PaymentPurpose Purpose { get; init; }

    /// <summary>
    /// Booking identifier when the payment is for a booking.
    /// </summary>
    public Guid? BookingId { get; init; }

    /// <summary>
    /// Subscription identifier when the payment is for a nurse subscription.
    /// </summary>
    public Guid? NurseSubscriptionId { get; init; }

    /// <summary>
    /// Amount to be paid.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Currency code.
    /// </summary>
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    /// Payment provider name.
    /// </summary>
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    /// Provider-side checkout reference.
    /// </summary>
    public string? ProviderReference { get; init; }

    /// <summary>
    /// Payment status.
    /// </summary>
    public PaymentStatus Status { get; init; }

    /// <summary>
    /// Provider-hosted checkout URL.
    /// </summary>
    public string CheckoutUrl { get; init; } = string.Empty;

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Subscription checkout returned after purchasing a paid plan.
/// </summary>
public sealed class SubscriptionCheckoutResponse
{
    /// <summary>
    /// Pending subscription created for the purchase.
    /// </summary>
    public Subscription.NurseSubscriptionResponse Subscription { get; init; } = null!;

    /// <summary>
    /// Pending payment and provider checkout details.
    /// </summary>
    public PaymentCheckoutResponse Payment { get; init; } = null!;
}

/// <summary>
/// Payment record returned in payment histories.
/// </summary>
public sealed class PaymentResponse
{
    /// <summary>
    /// Payment identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Payment purpose.
    /// </summary>
    public PaymentPurpose Purpose { get; init; }

    /// <summary>
    /// Booking identifier when the payment is for a booking.
    /// </summary>
    public Guid? BookingId { get; init; }

    /// <summary>
    /// Subscription identifier when the payment is for a nurse subscription.
    /// </summary>
    public Guid? NurseSubscriptionId { get; init; }

    /// <summary>
    /// Payer user identifier.
    /// </summary>
    public Guid PayerUserId { get; init; }

    /// <summary>
    /// Payment amount.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Currency code.
    /// </summary>
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    /// Payment provider name.
    /// </summary>
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    /// Provider-side reference.
    /// </summary>
    public string? ProviderReference { get; init; }

    /// <summary>
    /// Payment status.
    /// </summary>
    public PaymentStatus Status { get; init; }

    /// <summary>
    /// UTC time the payment was confirmed paid.
    /// </summary>
    public DateTime? PaidAt { get; init; }

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Last update timestamp (UTC).
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Acknowledgement returned for a payment webhook callback.
/// </summary>
public sealed class PaymentWebhookResponse
{
    /// <summary>
    /// Whether this callback changed payment state. False for replayed events.
    /// </summary>
    public bool Processed { get; init; }

    /// <summary>
    /// Human-readable result message.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// Admin refund payload.
/// </summary>
public sealed class RefundPaymentRequest
{
    /// <summary>
    /// Amount to refund. Must not exceed the paid amount minus earlier refunds.
    /// </summary>
    /// <example>100.00</example>
    public decimal Amount { get; set; }

    /// <summary>
    /// Reason for the refund (maximum 500 characters). Required.
    /// </summary>
    /// <example>Service could not be delivered.</example>
    public string? Reason { get; set; }
}

/// <summary>
/// Refund record returned after a refund is completed.
/// </summary>
public sealed class RefundResponse
{
    /// <summary>
    /// Refund identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Payment identifier.
    /// </summary>
    public Guid PaymentId { get; init; }

    /// <summary>
    /// Refunded amount.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Refund reason.
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// Refund status.
    /// </summary>
    public RefundStatus Status { get; init; }

    /// <summary>
    /// Provider-side refund reference.
    /// </summary>
    public string? ProviderReference { get; init; }

    /// <summary>
    /// Admin user identifier, or null for automatic refunds.
    /// </summary>
    public Guid? CreatedByUserId { get; init; }

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Nurse settlement record returned to administrators.
/// </summary>
public sealed class SettlementResponse
{
    /// <summary>
    /// Settlement identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Booking identifier.
    /// </summary>
    public Guid BookingId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Nurse full name.
    /// </summary>
    public string NurseFullName { get; init; } = string.Empty;

    /// <summary>
    /// Booking gross amount.
    /// </summary>
    public decimal GrossAmount { get; init; }

    /// <summary>
    /// Platform commission snapshot used for this settlement.
    /// </summary>
    public decimal CommissionPercent { get; init; }

    /// <summary>
    /// Commission amount retained by the platform.
    /// </summary>
    public decimal CommissionAmount { get; init; }

    /// <summary>
    /// Amount owed to the nurse.
    /// </summary>
    public decimal NetAmount { get; init; }

    /// <summary>
    /// Settlement status.
    /// </summary>
    public SettlementStatus Status { get; init; }

    /// <summary>
    /// UTC time the settlement was marked paid.
    /// </summary>
    public DateTime? PaidAt { get; init; }

    /// <summary>
    /// Payout reference recorded by an administrator.
    /// </summary>
    public string? PayoutReference { get; init; }

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Admin payload for marking a settlement paid.
/// </summary>
public sealed class MarkSettlementPaidRequest
{
    /// <summary>
    /// External payout or transfer reference (maximum 200 characters). Required.
    /// </summary>
    /// <example>PAYOUT-2026-0001</example>
    public string? PayoutReference { get; set; }
}

/// <summary>
/// Checkout request passed to the payment provider.
/// </summary>
public sealed record PaymentCheckoutRequest(
    Guid PaymentId,
    Guid PayerUserId,
    decimal Amount,
    string Currency,
    PaymentPurpose Purpose);

/// <summary>
/// Provider checkout result.
/// </summary>
public sealed record PaymentCheckoutResult(
    string ProviderReference,
    string CheckoutUrl);

/// <summary>
/// Normalized payment event parsed from a verified provider webhook.
/// </summary>
public sealed record PaymentWebhookEvent(
    string ProviderEventId,
    string ProviderReference,
    PaymentStatus Status);

/// <summary>
/// Refund request passed to the payment provider.
/// </summary>
public sealed record PaymentRefundRequest(
    Guid RefundId,
    Guid PaymentId,
    string ProviderReference,
    string? ProviderTransactionReference,
    decimal Amount,
    string Currency);

/// <summary>
/// Provider refund result.
/// </summary>
public sealed record PaymentRefundResult(
    bool Succeeded,
    string? ProviderReference);
