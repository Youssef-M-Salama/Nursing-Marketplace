using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class Offer
{
    public Guid Id { get; set; }

    public Guid CareRequestId { get; set; }

    public Guid NurseProfileId { get; set; }

    public decimal Price { get; set; }

    public PricingUnit PricingUnit { get; set; }

    public string? AvailabilityNote { get; set; }

    public string? Intro { get; set; }

    public string? Notes { get; set; }

    public OfferStatus Status { get; set; } = OfferStatus.Active;

    public uint RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public CareRequest CareRequest { get; set; } = null!;

    public NurseProfile NurseProfile { get; set; } = null!;

    public OfferUsage? OfferUsage { get; set; }
}
