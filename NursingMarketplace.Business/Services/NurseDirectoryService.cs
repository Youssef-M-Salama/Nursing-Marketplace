using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NurseDirectoryService(ApplicationDbContext db)
    : INurseDirectoryService
{
    public async Task<PublicNurseProfileResponse> GetPublicProfileAsync(
        Guid nurseProfileId,
        CancellationToken cancellationToken = default)
    {
        var profile = await db.NurseProfiles
            .AsNoTracking()
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.Governorate)
            .Include(p => p.Services)
            .ThenInclude(s => s.Service)
            .Include(p => p.ServiceAreas)
            .ThenInclude(a => a.City)
            .Include(p => p.Rates)
            .Include(p => p.Availability)
            .SingleOrDefaultAsync(
                p => p.Id == nurseProfileId
                    && p.Status == NurseStatus.Approved,
                cancellationToken)
            ?? throw BusinessException.NotFound(
                "NURSE_NOT_FOUND",
                "The nurse profile was not found.");

        return new PublicNurseProfileResponse
        {
            Id = profile.Id,
            FullName = profile.User.FullName,
            Gender = profile.Gender,
            Education = profile.Education,
            SpecialtyId = profile.SpecialtyId,
            SpecialtyNameAr = profile.Specialty.NameAr,
            SpecialtyNameEn = profile.Specialty.NameEn,
            GovernorateId = profile.GovernorateId,
            GovernorateNameAr = profile.Governorate.NameAr,
            GovernorateNameEn = profile.Governorate.NameEn,
            ExperienceYears = profile.ExperienceYears,
            Bio = profile.Bio,
            AverageRating = profile.AverageRating,
            RatingCount = profile.RatingCount,
            Services = profile.Services
                .OrderBy(s => s.Service.NameEn)
                .Select(s => new NurseServiceItemResponse
                {
                    ServiceId = s.ServiceId,
                    NameAr = s.Service.NameAr,
                    NameEn = s.Service.NameEn
                })
                .ToList(),
            ServiceAreas = profile.ServiceAreas
                .OrderBy(a => a.City.NameEn)
                .Select(a => new NurseServiceAreaResponse
                {
                    CityId = a.CityId,
                    GovernorateId = a.City.GovernorateId,
                    NameAr = a.City.NameAr,
                    NameEn = a.City.NameEn
                })
                .ToList(),
            Rates = profile.Rates
                .OrderBy(r => r.ServiceType)
                .ThenBy(r => r.PricingUnit)
                .Select(r => new NurseRateResponse
                {
                    ServiceType = r.ServiceType,
                    PricingUnit = r.PricingUnit,
                    Price = r.Price
                })
                .ToList(),
            Availability = profile.Availability
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new NurseAvailabilityResponse
                {
                    DayOfWeek = a.DayOfWeek,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime
                })
                .ToList()
        };
    }
}
