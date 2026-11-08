namespace NursingMarketplace.Business.Entities;

public class Specialty
{
    public int Id { get; set; }

    public string NameAr { get; set; } = null!;

    public string NameEn { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<ServiceSpecialty> ServiceSpecialties { get; set; }
        = new List<ServiceSpecialty>();
}
