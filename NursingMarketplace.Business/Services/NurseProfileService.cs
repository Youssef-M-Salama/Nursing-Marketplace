using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NurseProfileService(
    ApplicationDbContext db,
    IClock clock) : INurseProfileService
{
    public async Task<NurseProfileResponse> CreateAsync(
        Guid userId,
        NurseProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var (gender, education, bio) = ValidateFields(request);

        var referenceErrors = new ValidationCollector();
        await EnsureReferencesAsync(
            request,
            userId,
            referenceErrors,
            cancellationToken);
        referenceErrors.ThrowIfAny();

        var exists = await db.NurseProfiles
            .AnyAsync(p => p.UserId == userId, cancellationToken);

        if (exists)
        {
            throw BusinessException.Conflict(
                "NURSE_PROFILE_EXISTS",
                "A nurse profile already exists for this account.");
        }

        var now = clock.UtcNow;

        var profile = new NurseProfile
        {
            UserId = userId,
            Gender = gender,
            BirthDate = request.BirthDate,
            ProfilePictureFileId = request.ProfilePictureFileId,
            Education = education,
            SpecialtyId = request.SpecialtyId,
            ExperienceYears = request.ExperienceYears,
            Bio = bio,
            GovernorateId = request.GovernorateId,
            Status = NurseStatus.Draft,
            AverageRating = 0,
            RatingCount = 0,
            CreatedAt = now
        };

        db.NurseProfiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseProfileResponse> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await ProfilesWithDetails()
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw BusinessException.NotFound(
                "NURSE_PROFILE_NOT_FOUND",
                "The nurse profile was not found.");

        return ToResponse(profile);
    }

    public async Task<NurseProfileResponse> UpdateAsync(
        Guid userId,
        NurseProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var (gender, education, bio) = ValidateFields(request);

        var referenceErrors = new ValidationCollector();
        await EnsureReferencesAsync(
            request,
            userId,
            referenceErrors,
            cancellationToken);
        referenceErrors.ThrowIfAny();

        var sensitiveChange = profile.Gender != gender
            || profile.SpecialtyId != request.SpecialtyId;

        profile.Gender = gender;
        profile.BirthDate = request.BirthDate;
        profile.ProfilePictureFileId = request.ProfilePictureFileId;
        profile.Education = education;
        profile.SpecialtyId = request.SpecialtyId;
        profile.ExperienceYears = request.ExperienceYears;
        profile.Bio = bio;
        profile.GovernorateId = request.GovernorateId;
        profile.UpdatedAt = clock.UtcNow;

        if (sensitiveChange && profile.Status == NurseStatus.Approved)
        {
            profile.Status = NurseStatus.UnderReview;
            profile.ReviewedByUserId = null;
            profile.ReviewedAt = null;
        }

        await db.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseProfileResponse> ReplaceServicesAsync(
        Guid userId,
        IReadOnlyList<int> serviceIds,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var errors = new ValidationCollector();
        var ids = RequestValidator.RequiredIds(
            serviceIds,
            errors,
            "serviceIds");
        errors.ThrowIfAny();

        var activeIds = await db.Services
            .Where(s => ids.Contains(s.Id) && s.IsActive)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        if (activeIds.Count != ids.Count)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["serviceIds"] =
                    [
                        "One or more services were not found or are inactive."
                    ]
                });
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var requestedIds = ids.ToHashSet();
        var removed = profile.Services
            .Where(s => !requestedIds.Contains(s.ServiceId))
            .ToList();
        db.NurseServices.RemoveRange(removed);

        var existingIds = profile.Services
            .Select(s => s.ServiceId)
            .ToHashSet();

        foreach (var serviceId in ids)
        {
            if (existingIds.Contains(serviceId))
            {
                continue;
            }

            db.NurseServices.Add(new NurseService
            {
                NurseProfileId = profile.Id,
                ServiceId = serviceId
            });
        }

        profile.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseProfileResponse> ReplaceAreasAsync(
        Guid userId,
        IReadOnlyList<int> cityIds,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var errors = new ValidationCollector();
        var ids = RequestValidator.RequiredIds(cityIds, errors, "cityIds");
        errors.ThrowIfAny();

        var activeIds = await db.Cities
            .Where(c => ids.Contains(c.Id) && c.IsActive && c.Governorate.IsActive)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        if (activeIds.Count != ids.Count)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["cityIds"] =
                    [
                        "One or more cities were not found or are inactive."
                    ]
                });
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var requestedIds = ids.ToHashSet();
        var removed = profile.ServiceAreas
            .Where(a => !requestedIds.Contains(a.CityId))
            .ToList();
        db.NurseServiceAreas.RemoveRange(removed);

        var existingIds = profile.ServiceAreas
            .Select(a => a.CityId)
            .ToHashSet();

        foreach (var cityId in ids)
        {
            if (existingIds.Contains(cityId))
            {
                continue;
            }

            db.NurseServiceAreas.Add(new NurseServiceArea
            {
                NurseProfileId = profile.Id,
                CityId = cityId
            });
        }

        profile.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseProfileResponse> ReplaceRatesAsync(
        Guid userId,
        IReadOnlyList<NurseRateItem> rates,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var items = rates?.ToList() ?? [];
        var errors = new ValidationCollector();

        if (items.Count == 0)
        {
            errors.Add("rates", "At least one rate is required.");
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            if (!Enum.IsDefined(item.ServiceType))
            {
                errors.Add(
                    $"rates[{index}].serviceType",
                    "Service type is invalid.");
            }

            if (!Enum.IsDefined(item.PricingUnit))
            {
                errors.Add(
                    $"rates[{index}].pricingUnit",
                    "Pricing unit is invalid.");
            }

            if (item.Price < 0)
            {
                errors.Add(
                    $"rates[{index}].price",
                    "Price must be zero or greater.");
            }
        }

        if (items
            .GroupBy(item => new { item.ServiceType, item.PricingUnit })
            .Any(group => group.Count() > 1))
        {
            errors.Add(
                "rates",
                "Rates must be unique per service type and pricing unit.");
        }

        errors.ThrowIfAny();

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        db.NurseRates.RemoveRange(profile.Rates);

        foreach (var item in items)
        {
            db.NurseRates.Add(new NurseRate
            {
                NurseProfileId = profile.Id,
                ServiceType = item.ServiceType,
                PricingUnit = item.PricingUnit,
                Price = item.Price
            });
        }

        profile.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseProfileResponse> ReplaceAvailabilityAsync(
        Guid userId,
        IReadOnlyList<NurseAvailabilityItem> slots,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var items = slots?.ToList() ?? [];
        var errors = new ValidationCollector();

        if (items.Count == 0)
        {
            errors.Add("slots", "At least one availability slot is required.");
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            if (item.DayOfWeek is < 0 or > 6)
            {
                errors.Add(
                    $"slots[{index}].dayOfWeek",
                    "Day of week must be between 0 and 6.");
            }

            if (item.EndTime <= item.StartTime)
            {
                errors.Add(
                    $"slots[{index}].endTime",
                    "End time must be later than start time.");
            }
        }

        errors.ThrowIfAny();

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        db.NurseAvailability.RemoveRange(profile.Availability);

        foreach (var item in items)
        {
            db.NurseAvailability.Add(new NurseAvailability
            {
                NurseProfileId = profile.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime
            });
        }

        profile.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    public async Task<NurseDocumentResponse> AddDocumentAsync(
        Guid userId,
        NurseDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var errors = new ValidationCollector();

        if (!Enum.IsDefined(request.Type))
        {
            errors.Add("type", "Document type is invalid.");
        }

        var title = RequestValidator.OptionalText(
            request.Title,
            errors,
            "title",
            200);

        if (request.IssueDate is { } issueDate
            && request.ExpiryDate is { } expiryDate
            && expiryDate < issueDate)
        {
            errors.Add(
                "expiryDate",
                "Expiry date must be on or after the issue date.");
        }

        errors.ThrowIfAny();

        var file = await db.Files
            .AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == request.FileId, cancellationToken);

        if (file is null
            || file.OwnerUserId != userId
            || file.Purpose != FilePurpose.NurseDocument)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["fileId"] =
                    [
                        "The file was not found or is not a nurse document."
                    ]
                });
        }

        var now = clock.UtcNow;

        var document = new NurseDocument
        {
            NurseProfileId = profile.Id,
            Type = request.Type,
            Title = title,
            FileId = file.Id,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            CreatedAt = now
        };

        db.NurseDocuments.Add(document);
        profile.UpdatedAt = now;

        if (request.Type == NurseDocumentType.License
            && profile.Status == NurseStatus.Approved)
        {
            profile.Status = NurseStatus.UnderReview;
            profile.ReviewedByUserId = null;
            profile.ReviewedAt = null;
        }

        await db.SaveChangesAsync(cancellationToken);

        return new NurseDocumentResponse
        {
            Id = document.Id,
            Type = document.Type,
            Title = document.Title,
            FileId = document.FileId,
            FileName = file.FileName,
            ContentType = file.ContentType,
            IssueDate = document.IssueDate,
            ExpiryDate = document.ExpiryDate,
            CreatedAt = document.CreatedAt
        };
    }

    public async Task<IReadOnlyList<NurseDocumentResponse>> GetDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await db.NurseProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw BusinessException.NotFound(
                "NURSE_PROFILE_NOT_FOUND",
                "The nurse profile was not found.");

        return await db.NurseDocuments
            .AsNoTracking()
            .Include(d => d.File)
            .Where(d => d.NurseProfileId == profile.Id)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new NurseDocumentResponse
            {
                Id = d.Id,
                Type = d.Type,
                Title = d.Title,
                FileId = d.FileId,
                FileName = d.File.FileName,
                ContentType = d.File.ContentType,
                IssueDate = d.IssueDate,
                ExpiryDate = d.ExpiryDate,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteDocumentAsync(
        Guid userId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        var document = profile.Documents
            .SingleOrDefault(d => d.Id == documentId)
            ?? throw BusinessException.NotFound(
                "NURSE_DOCUMENT_NOT_FOUND",
                "The document was not found.");

        if (document.Type == NurseDocumentType.License
            && profile.Status == NurseStatus.Approved)
        {
            profile.Status = NurseStatus.UnderReview;
            profile.ReviewedByUserId = null;
            profile.ReviewedAt = null;
        }

        db.NurseDocuments.Remove(document);
        profile.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<NurseProfileResponse> SubmitAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await LoadForUserAsync(userId, cancellationToken);

        NurseStatusMachine.EnsureCanSubmit(profile.Status);

        var errors = new ValidationCollector();

        if (!Enum.IsDefined(profile.Gender))
        {
            errors.Add("gender", "Gender is required before submitting.");
        }

        if (profile.SpecialtyId <= 0)
        {
            errors.Add("specialtyId", "Specialty is required before submitting.");
        }

        if (profile.GovernorateId <= 0)
        {
            errors.Add(
                "governorateId",
                "Governorate is required before submitting.");
        }

        if (!profile.Documents.Any(
                d => d.Type == NurseDocumentType.License))
        {
            errors.Add(
                "documents",
                "At least one license document is required before submitting.");
        }

        errors.ThrowIfAny();

        profile.Status = NurseStatus.Pending;
        profile.SubmittedAt = clock.UtcNow;
        profile.RejectionReason = null;
        profile.ReviewedByUserId = null;
        profile.ReviewedAt = null;
        profile.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(profile.Id, cancellationToken);
    }

    private (Gender Gender, string? Education, string? Bio) ValidateFields(
        NurseProfileRequest request)
    {
        var errors = new ValidationCollector();

        if (request.Gender is null || !Enum.IsDefined(request.Gender.Value))
        {
            errors.Add("gender", "Gender is required.");
        }

        if (request.SpecialtyId <= 0)
        {
            errors.Add("specialtyId", "Specialty is required.");
        }

        if (request.GovernorateId <= 0)
        {
            errors.Add("governorateId", "Governorate is required.");
        }

        if (request.ExperienceYears < 0)
        {
            errors.Add(
                "experienceYears",
                "Experience years must be zero or greater.");
        }
        else if (request.ExperienceYears > 80)
        {
            errors.Add(
                "experienceYears",
                "Experience years must not exceed 80.");
        }

        if (request.BirthDate is { } birthDate
            && birthDate > DateOnly.FromDateTime(clock.UtcNow))
        {
            errors.Add("birthDate", "Birth date cannot be in the future.");
        }

        var education = RequestValidator.OptionalText(
            request.Education,
            errors,
            "education",
            500);

        var bio = RequestValidator.OptionalText(
            request.Bio,
            errors,
            "bio",
            2000);

        errors.ThrowIfAny();

        return (request.Gender!.Value, education, bio);
    }

    private async Task EnsureReferencesAsync(
        NurseProfileRequest request,
        Guid userId,
        ValidationCollector errors,
        CancellationToken cancellationToken)
    {
        if (request.SpecialtyId > 0)
        {
            var specialtyExists = await db.Specialties
                .AnyAsync(
                    s => s.Id == request.SpecialtyId && s.IsActive,
                    cancellationToken);

            if (!specialtyExists)
            {
                errors.Add(
                    "specialtyId",
                    "The specialty was not found or is inactive.");
            }
        }

        if (request.GovernorateId > 0)
        {
            var governorateExists = await db.Governorates
                .AnyAsync(
                    g => g.Id == request.GovernorateId && g.IsActive,
                    cancellationToken);

            if (!governorateExists)
            {
                errors.Add(
                    "governorateId",
                    "The governorate was not found or is inactive.");
            }
        }

        if (request.ProfilePictureFileId is { } fileId)
        {
            var file = await db.Files
                .AsNoTracking()
                .SingleOrDefaultAsync(f => f.Id == fileId, cancellationToken);

            if (file is null
                || file.OwnerUserId != userId
                || file.Purpose != FilePurpose.ProfilePicture)
            {
                errors.Add(
                    "profilePictureFileId",
                    "The profile picture file was not found or is invalid.");
            }
        }
    }

    private async Task<NurseProfile> LoadForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
        => await ProfilesWithDetails()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw BusinessException.NotFound(
                "NURSE_PROFILE_NOT_FOUND",
                "The nurse profile was not found.");

    private IQueryable<NurseProfile> ProfilesWithDetails()
        => db.NurseProfiles
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.Governorate)
            .Include(p => p.Documents)
            .Include(p => p.Services)
            .ThenInclude(s => s.Service)
            .Include(p => p.ServiceAreas)
            .ThenInclude(a => a.City)
            .Include(p => p.Rates)
            .Include(p => p.Availability);

    private async Task<NurseProfileResponse> BuildResponseAsync(
        Guid profileId,
        CancellationToken cancellationToken)
    {
        var profile = await ProfilesWithDetails()
            .AsNoTracking()
            .SingleAsync(p => p.Id == profileId, cancellationToken);

        return ToResponse(profile);
    }

    private static NurseProfileResponse ToResponse(NurseProfile profile)
        => new()
        {
            Id = profile.Id,
            UserId = profile.UserId,
            FullName = profile.User.FullName,
            Gender = profile.Gender,
            BirthDate = profile.BirthDate,
            ProfilePictureFileId = profile.ProfilePictureFileId,
            Education = profile.Education,
            SpecialtyId = profile.SpecialtyId,
            SpecialtyNameAr = profile.Specialty.NameAr,
            SpecialtyNameEn = profile.Specialty.NameEn,
            ExperienceYears = profile.ExperienceYears,
            Bio = profile.Bio,
            GovernorateId = profile.GovernorateId,
            GovernorateNameAr = profile.Governorate.NameAr,
            GovernorateNameEn = profile.Governorate.NameEn,
            Status = profile.Status,
            RejectionReason = profile.RejectionReason,
            SuspensionReason = profile.SuspensionReason,
            SubmittedAt = profile.SubmittedAt,
            ReviewedByUserId = profile.ReviewedByUserId,
            ReviewedAt = profile.ReviewedAt,
            AverageRating = profile.AverageRating,
            RatingCount = profile.RatingCount,
            CreatedAt = profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt,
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
