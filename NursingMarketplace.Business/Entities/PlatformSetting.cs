namespace NursingMarketplace.Business.Entities;

public class PlatformSetting
{
    public string Key { get; set; } = null!;

    public string Value { get; set; } = null!;

    public DateTime UpdatedAt { get; set; }
}
