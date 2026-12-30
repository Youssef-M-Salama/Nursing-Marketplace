namespace NursingMarketplace.Business.Entities;

public class PaymentEvent
{
    public Guid Id { get; set; }

    public string Provider { get; set; } = null!;

    public string ProviderEventId { get; set; } = null!;

    public Guid? PaymentId { get; set; }

    public string Payload { get; set; } = null!;

    public DateTime? ProcessedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public Payment? Payment { get; set; }
}
