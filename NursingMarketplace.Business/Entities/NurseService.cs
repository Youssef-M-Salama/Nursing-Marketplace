namespace NursingMarketplace.Business.Entities;

public class NurseService
{
    public Guid NurseProfileId { get; set; }

    public int ServiceId { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;

    public Service Service { get; set; } = null!;
}
