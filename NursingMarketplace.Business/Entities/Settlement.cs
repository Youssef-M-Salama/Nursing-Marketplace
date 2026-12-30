using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class Settlement
{
    public Guid Id { get; set; }

    public Guid BookingId { get; set; }

    public Guid NurseProfileId { get; set; }

    public decimal GrossAmount { get; set; }

    public decimal CommissionPercent { get; set; }

    public decimal CommissionAmount { get; set; }

    public decimal NetAmount { get; set; }

    public SettlementStatus Status { get; set; } = SettlementStatus.Pending;

    public DateTime? PaidAt { get; set; }

    public string? PayoutReference { get; set; }

    public DateTime CreatedAt { get; set; }

    public Booking Booking { get; set; } = null!;

    public NurseProfile NurseProfile { get; set; } = null!;
}
