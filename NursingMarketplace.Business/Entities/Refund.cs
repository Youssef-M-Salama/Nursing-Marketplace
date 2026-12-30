using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class Refund
{
    public Guid Id { get; set; }

    public Guid PaymentId { get; set; }

    public decimal Amount { get; set; }

    public string Reason { get; set; } = null!;

    public RefundStatus Status { get; set; } = RefundStatus.Pending;

    public string? ProviderReference { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Payment Payment { get; set; } = null!;

    public ApplicationUser? CreatedByUser { get; set; }
}
