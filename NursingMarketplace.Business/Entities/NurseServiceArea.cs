namespace NursingMarketplace.Business.Entities;

public class NurseServiceArea
{
    public Guid NurseProfileId { get; set; }

    public int CityId { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;

    public City City { get; set; } = null!;
}
