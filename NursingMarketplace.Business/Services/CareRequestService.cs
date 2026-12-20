using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class CareRequestService(
    ApplicationDbContext db,
    IClock clock,
    ISettingsService settings,
    IEligibilityService eligibility,
    ICurrentNurseAccessor nurseAccessor) : ICareRequestService
{
    private const int DefaultExpiryHours = 2;

    public async Task<CareRequestResponse> CreateAsync(
        Guid clientUserId,
        CreateCareRequestRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await db.PatientProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.Id == request.PatientProfileId
                     && p.ClientUserId == clientUserId
                     && !p.IsArchived,
                cancellationToken);

        var errors = new ValidationCollector();

        if (patient is null)
        {
            errors.Add(
                "patientProfileId",
                "The patient profile was not found.");
        }

        var now = clock.UtcNow;
        var expiryHours = await GetExpiryHoursAsync(cancellationToken);

        var fields = await ValidateFieldsAsync(
            request.ServiceType,
            request.SpecialtyId,
            request.ServiceId,
            request.RequiredQualifications,
            request.GovernorateId,
            request.CityId,
            request.AddressLine,
            request.Latitude,
            request.Longitude,
            request.StartAt,
            request.EndAt,
            request.ScheduleNotes,
            request.Budget,
            request.Instructions,
            expiryHours,
            now,
            errors,
            cancellationToken);

        errors.ThrowIfAny();

        var entity = new CareRequest
        {
            ClientUserId = clientUserId,
            PatientProfileId = patient!.Id,
            PatientGender = patient.Gender,
            ServiceType = fields.ServiceType,
            SpecialtyId = request.SpecialtyId,
            ServiceId = request.ServiceId,
            RequiredQualifications = fields.RequiredQualifications,
            GovernorateId = request.GovernorateId,
            CityId = request.CityId,
            AddressLine = fields.AddressLine,
            Latitude = fields.Latitude,
            Longitude = fields.Longitude,
            StartAt = fields.StartAt,
            EndAt = fields.EndAt,
            ScheduleNotes = fields.ScheduleNotes,
            Budget = fields.Budget,
            Instructions = fields.Instructions,
            Status = RequestStatus.Open,
            ExpiresAt = fields.ExpiresAt,
            CreatedAt = now
        };

        db.CareRequests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return await LoadClientResponseAsync(
            entity.Id,
            clientUserId,
            cancellationToken);
    }

    public async Task<PagedResponse<CareRequestSummaryResponse>> GetMineAsync(
        Guid clientUserId,
        RequestStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();

        if (status is { } statusValue && !Enum.IsDefined(statusValue))
        {
            errors.Add("status", "Status is invalid.");
        }

        errors.ThrowIfAny();

        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        var query = db.CareRequests
            .AsNoTracking()
            .Where(r => r.ClientUserId == clientUserId);

        if (status is { } filterStatus)
        {
            query = query.Where(r => r.Status == filterStatus);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(r => r.PatientProfile)
            .Include(r => r.Specialty)
            .Include(r => r.City)
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CareRequestSummaryResponse>
        {
            Items = items.Select(ToSummary).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<CareRequestResponse> GetAsync(
        Guid clientUserId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var entity = await ClientQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.Id == requestId && r.ClientUserId == clientUserId,
                cancellationToken)
            ?? throw NotFound();

        return ToClientResponse(entity);
    }

    public async Task<CareRequestResponse> UpdateAsync(
        Guid clientUserId,
        Guid requestId,
        UpdateCareRequestRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.CareRequests
            .SingleOrDefaultAsync(
                r => r.Id == requestId && r.ClientUserId == clientUserId,
                cancellationToken)
            ?? throw NotFound();

        if (entity.Status != RequestStatus.Open)
        {
            throw BusinessException.Conflict(
                "REQUEST_NOT_OPEN",
                "Only open care requests can be edited.");
        }

        var now = clock.UtcNow;
        var expiryHours = await GetExpiryHoursAsync(cancellationToken);
        var errors = new ValidationCollector();

        var fields = await ValidateFieldsAsync(
            request.ServiceType,
            request.SpecialtyId,
            request.ServiceId,
            request.RequiredQualifications,
            request.GovernorateId,
            request.CityId,
            request.AddressLine,
            request.Latitude,
            request.Longitude,
            request.StartAt,
            request.EndAt,
            request.ScheduleNotes,
            request.Budget,
            request.Instructions,
            expiryHours,
            now,
            errors,
            cancellationToken);

        errors.ThrowIfAny();

        entity.ServiceType = fields.ServiceType;
        entity.SpecialtyId = request.SpecialtyId;
        entity.ServiceId = request.ServiceId;
        entity.RequiredQualifications = fields.RequiredQualifications;
        entity.GovernorateId = request.GovernorateId;
        entity.CityId = request.CityId;
        entity.AddressLine = fields.AddressLine;
        entity.Latitude = fields.Latitude;
        entity.Longitude = fields.Longitude;
        entity.StartAt = fields.StartAt;
        entity.EndAt = fields.EndAt;
        entity.ScheduleNotes = fields.ScheduleNotes;
        entity.Budget = fields.Budget;
        entity.Instructions = fields.Instructions;
        entity.ExpiresAt = fields.ExpiresAt;
        entity.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return await LoadClientResponseAsync(
            entity.Id,
            clientUserId,
            cancellationToken);
    }

    public async Task<MessageResponse> CancelAsync(
        Guid clientUserId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.CareRequests
            .SingleOrDefaultAsync(
                r => r.Id == requestId && r.ClientUserId == clientUserId,
                cancellationToken)
            ?? throw NotFound();

        if (entity.Status != RequestStatus.Open)
        {
            throw BusinessException.Conflict(
                "REQUEST_NOT_OPEN",
                "Only open care requests can be cancelled.");
        }

        var now = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        entity.Status = RequestStatus.Cancelled;
        entity.UpdatedAt = now;

        var activeOffers = await db.Offers
            .Where(o => o.CareRequestId == entity.Id
                && o.Status == OfferStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var offer in activeOffers)
        {
            offer.Status = OfferStatus.Closed;
            offer.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MessageResponse { Message = "Care request cancelled." };
    }

    public async Task<CareRequestDocumentResponse> AddDocumentAsync(
        Guid clientUserId,
        Guid requestId,
        CareRequestDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.CareRequests
            .SingleOrDefaultAsync(
                r => r.Id == requestId && r.ClientUserId == clientUserId,
                cancellationToken)
            ?? throw NotFound();

        if (entity.Status != RequestStatus.Open)
        {
            throw BusinessException.Conflict(
                "REQUEST_NOT_OPEN",
                "Only open care requests can receive documents.");
        }

        var errors = new ValidationCollector();

        var file = await db.Files
            .AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == request.FileId, cancellationToken);

        if (file is null
            || file.OwnerUserId != clientUserId
            || file.Purpose != FilePurpose.RequestDocument)
        {
            errors.Add(
                "fileId",
                "The file was not found or is not a request document.");
        }
        else if (await db.RequestDocuments.AnyAsync(
                     d => d.RequestId == entity.Id && d.FileId == request.FileId,
                     cancellationToken))
        {
            errors.Add(
                "fileId",
                "The file is already attached to this request.");
        }

        errors.ThrowIfAny();

        var now = clock.UtcNow;

        db.RequestDocuments.Add(new RequestDocument
        {
            RequestId = entity.Id,
            FileId = request.FileId,
            CreatedAt = now
        });

        entity.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return new CareRequestDocumentResponse
        {
            RequestId = entity.Id,
            FileId = request.FileId,
            FileName = file!.FileName,
            ContentType = file.ContentType,
            CreatedAt = now
        };
    }

    public async Task<PagedResponse<NurseCareRequestSummaryResponse>> GetEligibleAsync(
        Guid userId,
        int? governorateId,
        ServiceType? serviceType,
        int? specialtyId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();

        if (serviceType is { } serviceTypeValue
            && !Enum.IsDefined(serviceTypeValue))
        {
            errors.Add("serviceType", "Service type is invalid.");
        }

        if (governorateId is <= 0)
        {
            errors.Add("governorateId", "Governorate identifier must be positive.");
        }

        if (specialtyId is <= 0)
        {
            errors.Add("specialtyId", "Specialty identifier must be positive.");
        }

        var fromUtc = from is { } fromValue ? NormalizeUtc(fromValue) : (DateTime?)null;
        var toUtc = to is { } toValue ? NormalizeUtc(toValue) : (DateTime?)null;

        if (fromUtc is { } start && toUtc is { } end && start > end)
        {
            errors.Add("from", "From must be earlier than or equal to to.");
        }

        errors.ThrowIfAny();

        var nurse = await nurseAccessor.RequireApprovedAsync(cancellationToken);

        IQueryable<CareRequest> query = eligibility
            .EligibleRequestsFor(nurse)
            .Include(r => r.Specialty)
            .Include(r => r.Service)
            .Include(r => r.Governorate)
            .Include(r => r.City);

        if (governorateId is { } governorate)
        {
            query = query.Where(r => r.GovernorateId == governorate);
        }

        if (serviceType is { } serviceTypeFilter)
        {
            query = query.Where(r => r.ServiceType == serviceTypeFilter);
        }

        if (specialtyId is { } specialty)
        {
            query = query.Where(r => r.SpecialtyId == specialty);
        }

        if (fromUtc is { } fromFilter)
        {
            query = query.Where(r => r.StartAt >= fromFilter);
        }

        if (toUtc is { } toFilter)
        {
            query = query.Where(r => r.StartAt <= toFilter);
        }

        var matched = await query
            .OrderBy(r => r.StartAt)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

        var slots = await db.NurseAvailability
            .AsNoTracking()
            .Where(a => a.NurseProfileId == nurse.Id)
            .ToListAsync(cancellationToken);

        var available = matched
            .Where(r => NurseAvailabilityChecker.Covers(slots, r.StartAt, r.EndAt))
            .ToList();

        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        return new PagedResponse<NurseCareRequestSummaryResponse>
        {
            Items = available
                .Skip((normalizedPage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .Select(ToNurseSummary)
                .ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = available.Count
        };
    }

    public async Task<NurseCareRequestDetailResponse> GetForNurseAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var nurse = await nurseAccessor.RequireApprovedAsync(cancellationToken);

        var entity = await db.CareRequests
            .AsNoTracking()
            .Include(r => r.Specialty)
            .Include(r => r.Service)
            .Include(r => r.Governorate)
            .Include(r => r.City)
            .SingleOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (entity is null)
        {
            throw NotFound();
        }

        try
        {
            eligibility.EnsureNurseCanServe(nurse, entity);
        }
        catch (BusinessException)
        {
            throw NotFound();
        }

        return ToNurseDetail(entity);
    }

    public async Task<int> ExpireDueAsync(
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var dueIds = await db.CareRequests
            .Where(r => r.Status == RequestStatus.Open
                && r.ExpiresAt <= now)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (dueIds.Count == 0)
        {
            return 0;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        await db.Offers
            .Where(o => o.Status == OfferStatus.Active
                && dueIds.Contains(o.CareRequestId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, OfferStatus.Expired)
                    .SetProperty(o => o.UpdatedAt, (DateTime?)now),
                cancellationToken);

        await db.CareRequests
            .Where(r => dueIds.Contains(r.Id))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, RequestStatus.Expired)
                    .SetProperty(r => r.UpdatedAt, (DateTime?)now),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return dueIds.Count;
    }

    private async Task<int> GetExpiryHoursAsync(CancellationToken cancellationToken)
    {
        var hours = await settings.GetIntAsync(
            PlatformSettingKeys.RequestExpiryHoursBeforeStart,
            DefaultExpiryHours,
            cancellationToken);

        return hours <= 0 ? DefaultExpiryHours : hours;
    }

    private async Task<ValidatedFields> ValidateFieldsAsync(
        ServiceType? serviceType,
        int specialtyId,
        int? serviceId,
        string? requiredQualifications,
        int governorateId,
        int cityId,
        string? addressLine,
        decimal? latitude,
        decimal? longitude,
        DateTime startAt,
        DateTime endAt,
        string? scheduleNotes,
        decimal? budget,
        string? instructions,
        int expiryHours,
        DateTime now,
        ValidationCollector errors,
        CancellationToken cancellationToken)
    {
        if (serviceType is null || !Enum.IsDefined(serviceType.Value))
        {
            errors.Add("serviceType", "Service type is required.");
        }

        var qualifications = RequestValidator.OptionalText(
            requiredQualifications,
            errors,
            "requiredQualifications",
            1000);

        var address = RequestValidator.RequiredName(
            addressLine,
            errors,
            "addressLine",
            500);

        var notes = RequestValidator.OptionalText(
            scheduleNotes,
            errors,
            "scheduleNotes",
            1000);

        var instructionsText = RequestValidator.OptionalText(
            instructions,
            errors,
            "instructions",
            2000);

        if (budget is < 0)
        {
            errors.Add("budget", "Budget cannot be negative.");
        }

        if (latitude is < -90 or > 90)
        {
            errors.Add("latitude", "Latitude must be between -90 and 90.");
        }

        if (longitude is < -180 or > 180)
        {
            errors.Add("longitude", "Longitude must be between -180 and 180.");
        }

        var start = NormalizeUtc(startAt);
        var end = NormalizeUtc(endAt);

        if (start <= now.AddHours(expiryHours))
        {
            errors.Add(
                "startAt",
                $"Start time must be at least {expiryHours} hours in the future.");
        }

        if (end <= start)
        {
            errors.Add("endAt", "End time must be later than start time.");
        }

        if (specialtyId <= 0)
        {
            errors.Add("specialtyId", "Specialty is required.");
        }
        else if (!await db.Specialties.AnyAsync(
                     s => s.Id == specialtyId && s.IsActive,
                     cancellationToken))
        {
            errors.Add(
                "specialtyId",
                "The specialty was not found or is inactive.");
        }

        if (serviceId is { } resolvedServiceId)
        {
            if (resolvedServiceId <= 0)
            {
                errors.Add("serviceId", "Service identifier is invalid.");
            }
            else if (!await db.Services.AnyAsync(
                         s => s.Id == resolvedServiceId
                              && s.IsActive
                              && s.ServiceSpecialties.Any(ss =>
                                  ss.SpecialtyId == specialtyId),
                         cancellationToken))
            {
                errors.Add(
                    "serviceId",
                    "The service was not found, is inactive, or is not linked to the selected specialty.");
            }
        }

        if (governorateId <= 0)
        {
            errors.Add("governorateId", "Governorate is required.");
        }
        else if (!await db.Governorates.AnyAsync(
                     g => g.Id == governorateId && g.IsActive,
                     cancellationToken))
        {
            errors.Add(
                "governorateId",
                "The governorate was not found or is inactive.");
        }

        if (cityId <= 0)
        {
            errors.Add("cityId", "City is required.");
        }
        else if (!await db.Cities.AnyAsync(
                     c => c.Id == cityId
                          && c.IsActive
                          && c.GovernorateId == governorateId,
                     cancellationToken))
        {
            errors.Add(
                "cityId",
                "The city was not found, is inactive, or does not belong to the selected governorate.");
        }

        return new ValidatedFields(
            serviceType ?? default,
            qualifications,
            address,
            latitude,
            longitude,
            start,
            end,
            notes,
            budget,
            instructionsText,
            start.AddHours(-expiryHours));
    }

    private IQueryable<CareRequest> ClientQuery()
        => db.CareRequests
            .Include(r => r.PatientProfile)
            .Include(r => r.Specialty)
            .Include(r => r.Service)
            .Include(r => r.Governorate)
            .Include(r => r.City)
            .Include(r => r.Documents)
            .ThenInclude(d => d.File);

    private async Task<CareRequestResponse> LoadClientResponseAsync(
        Guid requestId,
        Guid clientUserId,
        CancellationToken cancellationToken)
    {
        var entity = await ClientQuery()
            .AsNoTracking()
            .SingleAsync(
                r => r.Id == requestId && r.ClientUserId == clientUserId,
                cancellationToken);

        return ToClientResponse(entity);
    }

    private static CareRequestSummaryResponse ToSummary(CareRequest request)
        => new()
        {
            Id = request.Id,
            PatientProfileId = request.PatientProfileId,
            PatientFullName = request.PatientProfile.FullName,
            ServiceType = request.ServiceType,
            SpecialtyId = request.SpecialtyId,
            SpecialtyNameAr = request.Specialty.NameAr,
            SpecialtyNameEn = request.Specialty.NameEn,
            CityId = request.CityId,
            CityNameAr = request.City.NameAr,
            CityNameEn = request.City.NameEn,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            Budget = request.Budget,
            Status = request.Status,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = request.CreatedAt
        };

    private static CareRequestResponse ToClientResponse(CareRequest request)
        => new()
        {
            Id = request.Id,
            PatientProfileId = request.PatientProfileId,
            PatientFullName = request.PatientProfile.FullName,
            PatientGender = request.PatientGender,
            ServiceType = request.ServiceType,
            SpecialtyId = request.SpecialtyId,
            SpecialtyNameAr = request.Specialty.NameAr,
            SpecialtyNameEn = request.Specialty.NameEn,
            ServiceId = request.ServiceId,
            ServiceNameAr = request.Service?.NameAr,
            ServiceNameEn = request.Service?.NameEn,
            RequiredQualifications = request.RequiredQualifications,
            GovernorateId = request.GovernorateId,
            GovernorateNameAr = request.Governorate.NameAr,
            GovernorateNameEn = request.Governorate.NameEn,
            CityId = request.CityId,
            CityNameAr = request.City.NameAr,
            CityNameEn = request.City.NameEn,
            AddressLine = request.AddressLine,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            ScheduleNotes = request.ScheduleNotes,
            Budget = request.Budget,
            Instructions = request.Instructions,
            Status = request.Status,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = request.CreatedAt,
            UpdatedAt = request.UpdatedAt,
            Documents = request.Documents
                .OrderBy(d => d.CreatedAt)
                .ThenBy(d => d.FileId)
                .Select(ToDocumentResponse)
                .ToList()
        };

    private static CareRequestDocumentResponse ToDocumentResponse(
        RequestDocument document)
        => new()
        {
            RequestId = document.RequestId,
            FileId = document.FileId,
            FileName = document.File.FileName,
            ContentType = document.File.ContentType,
            CreatedAt = document.CreatedAt
        };

    private static NurseCareRequestSummaryResponse ToNurseSummary(
        CareRequest request)
        => new()
        {
            Id = request.Id,
            ServiceType = request.ServiceType,
            SpecialtyId = request.SpecialtyId,
            SpecialtyNameAr = request.Specialty.NameAr,
            SpecialtyNameEn = request.Specialty.NameEn,
            ServiceId = request.ServiceId,
            ServiceNameAr = request.Service?.NameAr,
            ServiceNameEn = request.Service?.NameEn,
            RequiredQualifications = request.RequiredQualifications,
            GovernorateId = request.GovernorateId,
            GovernorateNameAr = request.Governorate.NameAr,
            GovernorateNameEn = request.Governorate.NameEn,
            CityId = request.CityId,
            CityNameAr = request.City.NameAr,
            CityNameEn = request.City.NameEn,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            Budget = request.Budget,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = request.CreatedAt
        };

    private static NurseCareRequestDetailResponse ToNurseDetail(
        CareRequest request)
        => new()
        {
            Id = request.Id,
            PatientGender = request.PatientGender,
            ServiceType = request.ServiceType,
            SpecialtyId = request.SpecialtyId,
            SpecialtyNameAr = request.Specialty.NameAr,
            SpecialtyNameEn = request.Specialty.NameEn,
            ServiceId = request.ServiceId,
            ServiceNameAr = request.Service?.NameAr,
            ServiceNameEn = request.Service?.NameEn,
            RequiredQualifications = request.RequiredQualifications,
            GovernorateId = request.GovernorateId,
            GovernorateNameAr = request.Governorate.NameAr,
            GovernorateNameEn = request.Governorate.NameEn,
            CityId = request.CityId,
            CityNameAr = request.City.NameAr,
            CityNameEn = request.City.NameEn,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            ScheduleNotes = request.ScheduleNotes,
            Budget = request.Budget,
            Instructions = request.Instructions,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = request.CreatedAt,
            UpdatedAt = request.UpdatedAt
        };

    private static DateTime NormalizeUtc(DateTime value)
        => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static BusinessException NotFound()
        => BusinessException.NotFound(
            "REQUEST_NOT_FOUND",
            "The care request was not found.");

    private sealed record ValidatedFields(
        ServiceType ServiceType,
        string? RequiredQualifications,
        string AddressLine,
        decimal? Latitude,
        decimal? Longitude,
        DateTime StartAt,
        DateTime EndAt,
        string? ScheduleNotes,
        decimal? Budget,
        string? Instructions,
        DateTime ExpiresAt);
}
