using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class Payment
{
    public Guid Id { get; set; }

    public PaymentPurpose Purpose { get; set; }

    public Guid? BookingId { get; set; }

    public Guid? NurseSubscriptionId { get; set; }

    public Guid PayerUserId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "EGP";

    public string Provider { get; set; } = null!;

    public string? ProviderReference { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Booking? Booking { get; set; }

    public NurseSubscription? NurseSubscription { get; set; }

    public ApplicationUser PayerUser { get; set; } = null!;

    public ICollection<PaymentEvent> Events { get; set; }
        = new List<PaymentEvent>();

    public ICollection<Refund> Refunds { get; set; }
        = new List<Refund>();
}
