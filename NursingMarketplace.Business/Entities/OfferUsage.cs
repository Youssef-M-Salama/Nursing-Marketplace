namespace NursingMarketplace.Business.Entities;

public class OfferUsage
{
    public Guid Id { get; set; }

    public Guid NurseSubscriptionId { get; set; }

    public Guid NurseProfileId { get; set; }

    public Guid OfferId { get; set; }

    public string PeriodKey { get; set; } = null!;

    public DateTime UsedAt { get; set; }

    public NurseSubscription NurseSubscription { get; set; } = null!;

    public NurseProfile NurseProfile { get; set; } = null!;

    public Offer Offer { get; set; } = null!;
}
