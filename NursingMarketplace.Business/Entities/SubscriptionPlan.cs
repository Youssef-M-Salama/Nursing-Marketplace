using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class SubscriptionPlan
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public decimal Price { get; set; }

    public int? DurationDays { get; set; }

    public int? OfferQuota { get; set; }

    public bool IsUnlimited { get; set; }

    public QuotaPeriod QuotaPeriod { get; set; }

    public bool IsFree { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<NurseSubscription> Subscriptions { get; set; }
        = new List<NurseSubscription>();
}
