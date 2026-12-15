using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class NurseSubscription
{
    public Guid Id { get; set; }

    public Guid NurseProfileId { get; set; }

    public int PlanId { get; set; }

    public string PlanName { get; set; } = null!;

    public decimal Price { get; set; }

    public int? OfferQuota { get; set; }

    public bool IsUnlimited { get; set; }

    public QuotaPeriod QuotaPeriod { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    public SubscriptionStatus Status { get; set; }

    public Guid? GrantedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public uint RowVersion { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;

    public SubscriptionPlan Plan { get; set; } = null!;

    public ApplicationUser? GrantedByUser { get; set; }

    public ICollection<OfferUsage> Usages { get; set; }
        = new List<OfferUsage>();
}
