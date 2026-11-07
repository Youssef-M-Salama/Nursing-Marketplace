
using Microsoft.AspNetCore.Identity;

namespace NursingMarketplace.Business.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string PreferredLanguage { get; set; } = "ar";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser()
    {
        Id = Guid.CreateVersion7();
        LockoutEnabled = true;
    }

    // Navigation properties
    public ICollection<RefreshToken> RefreshTokens { get; set; }
        = new List<RefreshToken>();

    public ICollection<OtpCode> OtpCodes { get; set; }
        = new List<OtpCode>();

    public ICollection<AuditLog> AuditLogs { get; set; }
        = new List<AuditLog>();
}
