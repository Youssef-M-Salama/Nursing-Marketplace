namespace NursingMarketplace.Business.Entities;

public class NurseAvailability
{
    public Guid Id { get; set; }

    public Guid NurseProfileId { get; set; }

    public int DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;
}
