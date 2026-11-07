using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class OtpCode
{
    public OtpCode()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public OtpPurpose Purpose { get; set; }

    public string CodeHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public int Attempts { get; set; }

    public DateTime CreatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
