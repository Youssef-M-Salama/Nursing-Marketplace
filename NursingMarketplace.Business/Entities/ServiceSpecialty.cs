namespace NursingMarketplace.Business.Entities;

public class ServiceSpecialty
{
    public int ServiceId { get; set; }

    public int SpecialtyId { get; set; }

    public Service Service { get; set; } = null!;

    public Specialty Specialty { get; set; } = null!;
}
