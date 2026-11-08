using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AdminReferenceService(
    ApplicationDbContext db,
    IAuditService auditService,
    IMemoryCache cache,
    IClock clock) : IAdminReferenceService
{
    public async Task<IReadOnlyList<AdminGovernorateResponse>> GetGovernoratesAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await db.Governorates
            .AsNoTracking()
            .OrderBy(g => g.NameEn)
            .Select(g => new AdminGovernorateResponse
            {
                Id = g.Id,
                NameAr = g.NameAr,
                NameEn = g.NameEn,
                IsActive = g.IsActive
            })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<AdminGovernorateResponse> SetGovernorateActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var governorate = await db.Governorates
            .SingleOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "GOVERNORATE_NOT_FOUND",
                "The governorate was not found.");

        governorate.IsActive = isActive;
        governorate.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.GovernorateStatusChanged",
            nameof(Governorate),
            null,
            new { governorate.Id, governorate.IsActive },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(governorate);
    }

    public async Task<IReadOnlyList<AdminCityResponse>> GetCitiesAsync(
        int? governorateId,
        CancellationToken cancellationToken = default)
    {
        var query = db.Cities
            .AsNoTracking()
            .Where(c => governorateId == null || c.GovernorateId == governorateId);

        var items = await query
            .OrderBy(c => c.NameEn)
            .Select(c => new AdminCityResponse
            {
                Id = c.Id,
                GovernorateId = c.GovernorateId,
                NameAr = c.NameAr,
                NameEn = c.NameEn,
                IsActive = c.IsActive
            })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<AdminCityResponse> SetCityActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var city = await db.Cities
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "CITY_NOT_FOUND",
                "The city was not found.");

        city.IsActive = isActive;
        city.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.CityStatusChanged",
            nameof(City),
            null,
            new { city.Id, city.GovernorateId, city.IsActive },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(city);
    }

    public async Task<IReadOnlyList<AdminSpecialtyResponse>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.NameEn)
            .Select(s => new AdminSpecialtyResponse
            {
                Id = s.Id,
                NameAr = s.NameAr,
                NameEn = s.NameEn,
                Description = s.Description,
                IsActive = s.IsActive
            })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<AdminSpecialtyResponse> CreateSpecialtyAsync(
        SpecialtyRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var (nameAr, nameEn, description) = await ValidateSpecialtyAsync(
            request,
            null,
            cancellationToken);

        var specialty = new Specialty
        {
            NameAr = nameAr,
            NameEn = nameEn,
            Description = description,
            IsActive = true
        };

        db.Specialties.Add(specialty);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SpecialtyCreated",
            nameof(Specialty),
            null,
            new { specialty.Id, specialty.NameEn },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(specialty);
    }

    public async Task<AdminSpecialtyResponse> UpdateSpecialtyAsync(
        int id,
        SpecialtyRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var specialty = await db.Specialties
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "SPECIALTY_NOT_FOUND",
                "The specialty was not found.");

        var (nameAr, nameEn, description) = await ValidateSpecialtyAsync(
            request,
            id,
            cancellationToken);

        specialty.NameAr = nameAr;
        specialty.NameEn = nameEn;
        specialty.Description = description;
        specialty.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SpecialtyUpdated",
            nameof(Specialty),
            null,
            new { specialty.Id, specialty.NameEn },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(specialty);
    }

    public async Task<AdminSpecialtyResponse> SetSpecialtyActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var specialty = await db.Specialties
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "SPECIALTY_NOT_FOUND",
                "The specialty was not found.");

        specialty.IsActive = isActive;
        specialty.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SpecialtyStatusChanged",
            nameof(Specialty),
            null,
            new { specialty.Id, specialty.NameEn, specialty.IsActive },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(specialty);
    }

    public async Task<IReadOnlyList<AdminServiceResponse>> GetServicesAsync(
        CancellationToken cancellationToken = default)
    {
        var services = await db.Services
            .AsNoTracking()
            .Include(s => s.ServiceSpecialties)
            .OrderBy(s => s.NameEn)
            .ToListAsync(cancellationToken);

        return services
            .Select(ToResponse)
            .ToList();
    }

    public async Task<AdminServiceResponse> CreateServiceAsync(
        ServiceRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var (nameAr, nameEn, specialtyIds) = await ValidateServiceAsync(
            request,
            null,
            cancellationToken);

        var service = new Service
        {
            NameAr = nameAr,
            NameEn = nameEn,
            IsActive = true
        };

        foreach (var specialtyId in specialtyIds)
        {
            service.ServiceSpecialties.Add(new ServiceSpecialty
            {
                Service = service,
                SpecialtyId = specialtyId
            });
        }

        db.Services.Add(service);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.ServiceCreated",
            nameof(Service),
            null,
            new { service.Id, service.NameEn, SpecialtyIds = specialtyIds },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(service);
    }

    public async Task<AdminServiceResponse> UpdateServiceAsync(
        int id,
        ServiceRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var service = await db.Services
            .Include(s => s.ServiceSpecialties)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "SERVICE_NOT_FOUND",
                "The service was not found.");

        var (nameAr, nameEn, specialtyIds) = await ValidateServiceAsync(
            request,
            id,
            cancellationToken);

        service.NameAr = nameAr;
        service.NameEn = nameEn;
        service.UpdatedAt = clock.UtcNow;

        var requestedIds = specialtyIds.ToHashSet();

        var removedLinks = service.ServiceSpecialties
            .Where(ss => !requestedIds.Contains(ss.SpecialtyId))
            .ToList();

        foreach (var link in removedLinks)
        {
            db.ServiceSpecialties.Remove(link);
            service.ServiceSpecialties.Remove(link);
        }

        var existingIds = service.ServiceSpecialties
            .Select(ss => ss.SpecialtyId)
            .ToHashSet();

        foreach (var specialtyId in specialtyIds)
        {
            if (existingIds.Contains(specialtyId))
            {
                continue;
            }

            service.ServiceSpecialties.Add(new ServiceSpecialty
            {
                ServiceId = service.Id,
                SpecialtyId = specialtyId
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.ServiceUpdated",
            nameof(Service),
            null,
            new { service.Id, service.NameEn, SpecialtyIds = specialtyIds },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(service);
    }

    public async Task<AdminServiceResponse> SetServiceActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var service = await db.Services
            .Include(s => s.ServiceSpecialties)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "SERVICE_NOT_FOUND",
                "The service was not found.");

        service.IsActive = isActive;
        service.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.ServiceStatusChanged",
            nameof(Service),
            null,
            new { service.Id, service.NameEn, service.IsActive },
            ipAddress,
            cancellationToken);

        ReferenceCacheKeys.Invalidate(cache);

        return ToResponse(service);
    }

    private async Task<(string NameAr, string NameEn, string? Description)>
        ValidateSpecialtyAsync(
            SpecialtyRequest request,
            int? excludeId,
            CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var nameAr = RequestValidator.RequiredName(request.NameAr, errors, "nameAr");
        var nameEn = RequestValidator.RequiredName(request.NameEn, errors, "nameEn");
        var description = RequestValidator.OptionalText(
            request.Description,
            errors,
            "description",
            500);

        errors.ThrowIfAny();

        await EnsureSpecialtyNameAvailableAsync(
            nameEn,
            excludeId,
            cancellationToken);

        return (nameAr, nameEn, description);
    }

    private async Task<(string NameAr, string NameEn, IReadOnlyList<int> SpecialtyIds)>
        ValidateServiceAsync(
            ServiceRequest request,
            int? excludeId,
            CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var nameAr = RequestValidator.RequiredName(request.NameAr, errors, "nameAr");
        var nameEn = RequestValidator.RequiredName(request.NameEn, errors, "nameEn");
        var specialtyIds = RequestValidator.RequiredIds(
            request.SpecialtyIds,
            errors,
            "specialtyIds");

        errors.ThrowIfAny();

        var existingIds = await db.Specialties
            .Where(s => specialtyIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        if (existingIds.Count != specialtyIds.Count)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["specialtyIds"] = ["One or more specialties were not found."]
                });
        }

        await EnsureServiceNameAvailableAsync(
            nameEn,
            excludeId,
            cancellationToken);

        return (nameAr, nameEn, specialtyIds);
    }

    private async Task EnsureSpecialtyNameAvailableAsync(
        string nameEn,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        var normalized = nameEn.ToLower();

        var exists = excludeId is null
            ? await db.Specialties.AnyAsync(
                s => s.NameEn.ToLower() == normalized,
                cancellationToken)
            : await db.Specialties.AnyAsync(
                s => s.NameEn.ToLower() == normalized
                    && s.Id != excludeId.Value,
                cancellationToken);

        if (exists)
        {
            throw BusinessException.Conflict(
                "SPECIALTY_EXISTS",
                "A specialty with this English name already exists.");
        }
    }

    private async Task EnsureServiceNameAvailableAsync(
        string nameEn,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        var normalized = nameEn.ToLower();

        var exists = excludeId is null
            ? await db.Services.AnyAsync(
                s => s.NameEn.ToLower() == normalized,
                cancellationToken)
            : await db.Services.AnyAsync(
                s => s.NameEn.ToLower() == normalized
                    && s.Id != excludeId.Value,
                cancellationToken);

        if (exists)
        {
            throw BusinessException.Conflict(
                "SERVICE_EXISTS",
                "A service with this English name already exists.");
        }
    }

    private static AdminGovernorateResponse ToResponse(Governorate governorate)
        => new()
        {
            Id = governorate.Id,
            NameAr = governorate.NameAr,
            NameEn = governorate.NameEn,
            IsActive = governorate.IsActive
        };

    private static AdminCityResponse ToResponse(City city)
        => new()
        {
            Id = city.Id,
            GovernorateId = city.GovernorateId,
            NameAr = city.NameAr,
            NameEn = city.NameEn,
            IsActive = city.IsActive
        };

    private static AdminSpecialtyResponse ToResponse(Specialty specialty)
        => new()
        {
            Id = specialty.Id,
            NameAr = specialty.NameAr,
            NameEn = specialty.NameEn,
            Description = specialty.Description,
            IsActive = specialty.IsActive
        };

    private static AdminServiceResponse ToResponse(Service service)
        => new()
        {
            Id = service.Id,
            NameAr = service.NameAr,
            NameEn = service.NameEn,
            IsActive = service.IsActive,
            SpecialtyIds = service.ServiceSpecialties
                .Select(ss => ss.SpecialtyId)
                .OrderBy(id => id)
                .ToList()
        };
}
