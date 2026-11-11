using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class NurseRate
{
    public Guid Id { get; set; }

    public Guid NurseProfileId { get; set; }

    public ServiceType ServiceType { get; set; }

    public PricingUnit PricingUnit { get; set; }

    public decimal Price { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;
}
