namespace NursingMarketplace.Business.Entities;

public class Notification
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Type { get; set; } = null!;

    public string TitleAr { get; set; } = null!;

    public string TitleEn { get; set; } = null!;

    public string BodyAr { get; set; } = null!;

    public string BodyEn { get; set; } = null!;

    public string? DataJson { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
