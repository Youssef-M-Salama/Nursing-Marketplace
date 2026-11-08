using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Reference;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class ReferenceService(
    ApplicationDbContext db,
    IMemoryCache cache) : IReferenceService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public Task<IReadOnlyList<GovernorateResponse>> GetGovernoratesAsync(
        CancellationToken cancellationToken = default)
        => GetOrCreateAsync(
            ReferenceCacheKeys.Governorates,
            async () =>
            {
                var items = await db.Governorates
                    .AsNoTracking()
                    .Where(g => g.IsActive)
                    .OrderBy(g => g.NameEn)
                    .Select(g => new GovernorateResponse
                    {
                        Id = g.Id,
                        NameAr = g.NameAr,
                        NameEn = g.NameEn
                    })
                    .ToListAsync(cancellationToken);

                return (IReadOnlyList<GovernorateResponse>)items;
            });

    public async Task<IReadOnlyList<CityResponse>> GetCitiesAsync(
        int governorateId,
        CancellationToken cancellationToken = default)
    {
        var governorates = await GetGovernoratesAsync(cancellationToken);

        if (governorates.All(g => g.Id != governorateId))
        {
            throw BusinessException.NotFound(
                "GOVERNORATE_NOT_FOUND",
                "The governorate was not found.");
        }

        var cities = await GetOrCreateAsync(
            ReferenceCacheKeys.Cities,
            async () =>
            {
                var items = await db.Cities
                    .AsNoTracking()
                    .Where(c => c.IsActive && c.Governorate.IsActive)
                    .OrderBy(c => c.NameEn)
                    .Select(c => new CityResponse
                    {
                        Id = c.Id,
                        GovernorateId = c.GovernorateId,
                        NameAr = c.NameAr,
                        NameEn = c.NameEn
                    })
                    .ToListAsync(cancellationToken);

                return (IReadOnlyList<CityResponse>)items;
            });

        return cities
            .Where(c => c.GovernorateId == governorateId)
            .ToList();
    }

    public Task<IReadOnlyList<SpecialtyResponse>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default)
        => GetOrCreateAsync(
            ReferenceCacheKeys.Specialties,
            async () =>
            {
                var items = await db.Specialties
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.NameEn)
                    .Select(s => new SpecialtyResponse
                    {
                        Id = s.Id,
                        NameAr = s.NameAr,
                        NameEn = s.NameEn,
                        Description = s.Description
                    })
                    .ToListAsync(cancellationToken);

                return (IReadOnlyList<SpecialtyResponse>)items;
            });

    public async Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(
        int? specialtyId = null,
        CancellationToken cancellationToken = default)
    {
        var services = await GetOrCreateAsync(
            ReferenceCacheKeys.Services,
            async () =>
            {
                var rows = await db.Services
                    .AsNoTracking()
                    .Where(s => s.IsActive
                        && s.ServiceSpecialties.Any(ss => ss.Specialty.IsActive))
                    .OrderBy(s => s.NameEn)
                    .Select(s => new
                    {
                        s.Id,
                        s.NameAr,
                        s.NameEn,
                        SpecialtyIds = s.ServiceSpecialties
                            .Where(ss => ss.Specialty.IsActive)
                            .Select(ss => ss.SpecialtyId)
                            .ToList()
                    })
                    .ToListAsync(cancellationToken);

                return (IReadOnlyList<ServiceResponse>)rows
                    .Select(s => new ServiceResponse
                    {
                        Id = s.Id,
                        NameAr = s.NameAr,
                        NameEn = s.NameEn,
                        SpecialtyIds = s.SpecialtyIds
                    })
                    .ToList();
            });

        if (specialtyId is null)
        {
            return services;
        }

        var specialties = await GetSpecialtiesAsync(cancellationToken);

        if (specialties.All(s => s.Id != specialtyId.Value))
        {
            throw BusinessException.NotFound(
                "SPECIALTY_NOT_FOUND",
                "The specialty was not found.");
        }

        return services
            .Where(s => s.SpecialtyIds.Contains(specialtyId.Value))
            .ToList();
    }

    public IReadOnlyList<ServiceType> GetServiceTypes()
        => Enum.GetValues<ServiceType>();

    private async Task<IReadOnlyList<T>> GetOrCreateAsync<T>(
        string key,
        Func<Task<IReadOnlyList<T>>> factory)
    {
        if (cache.TryGetValue(key, out IReadOnlyList<T>? cached)
            && cached is not null)
        {
            return cached;
        }

        var value = await factory();

        cache.Set(key, value, CacheDuration);

        return value;
    }
}
