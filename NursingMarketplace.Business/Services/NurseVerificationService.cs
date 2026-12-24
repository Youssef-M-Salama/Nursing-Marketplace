using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NurseVerificationService(
    ApplicationDbContext db,
    IAuditService auditService,
    INotificationService notificationService,
    ISubscriptionService subscriptionService,
    IBookingService bookingService,
    IClock clock) : INurseVerificationService
{
    public async Task<PagedResponse<AdminNurseListItemResponse>> GetNursesAsync(
        AdminNurseQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Status is { } status && !Enum.IsDefined(status))
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["status"] = ["Status is invalid."]
                });
        }

        var (page, pageSize) = Pagination.Normalize(query.Page, query.PageSize);

        var nursesQuery = db.NurseProfiles.AsNoTracking();

        if (query.Status is { } statusFilter)
        {
            nursesQuery = nursesQuery.Where(p => p.Status == statusFilter);
        }

        var total = await nursesQuery.CountAsync(cancellationToken);

        var items = await nursesQuery
            .OrderByDescending(p => p.SubmittedAt ?? p.CreatedAt)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new AdminNurseListItemResponse
            {
                Id = p.Id,
                UserId = p.UserId,
                FullName = p.User.FullName,
                PhoneNumber = p.User.PhoneNumber,
                Email = p.User.Email,
                Gender = p.Gender,
                SpecialtyId = p.SpecialtyId,
                SpecialtyNameEn = p.Specialty.NameEn,
                GovernorateId = p.GovernorateId,
                GovernorateNameEn = p.Governorate.NameEn,
                Status = p.Status,
                ExperienceYears = p.ExperienceYears,
                AverageRating = p.AverageRating,
                RatingCount = p.RatingCount,
                CreatedAt = p.CreatedAt,
                SubmittedAt = p.SubmittedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<AdminNurseListItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            Total = total
        };
    }

    public async Task<AdminNurseDetailResponse> GetNurseAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var profile = await DetailQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw NotFound();

        return ToDetail(profile);
    }

    public Task<AdminNurseDetailResponse> StartReviewAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
        => TransitionAsync(
            id,
            actorUserId,
            profile => NurseStatusMachine.EnsureCanStartReview(profile.Status),
            profile => profile.Status = NurseStatus.UnderReview,
            "Admin.NurseReviewStarted",
            "NurseReviewStarted",
            "Your profile is now under review.",
            ipAddress,
            cancellationToken);

    public Task<AdminNurseDetailResponse> ApproveAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
        => TransitionAsync(
            id,
            actorUserId,
            profile => NurseStatusMachine.EnsureCanApprove(profile.Status),
            profile =>
            {
                profile.Status = NurseStatus.Approved;
                profile.RejectionReason = null;
                profile.SuspensionReason = null;
            },
            "Admin.NurseApproved",
            "NurseApproved",
            "Your nurse profile has been approved.",
            ipAddress,
            cancellationToken);

    public async Task<AdminNurseDetailResponse> RejectAsync(
        Guid id,
        string reason,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var validatedReason = ValidateReason(reason);

        return await TransitionAsync(
            id,
            actorUserId,
            profile => NurseStatusMachine.EnsureCanReject(profile.Status),
            profile =>
            {
                profile.Status = NurseStatus.Rejected;
                profile.RejectionReason = validatedReason;
            },
            "Admin.NurseRejected",
            "NurseRejected",
            $"Your nurse profile was rejected: {validatedReason}",
            ipAddress,
            cancellationToken);
    }

    public async Task<AdminNurseDetailResponse> SuspendAsync(
        Guid id,
        string reason,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var validatedReason = ValidateReason(reason);

        return await TransitionAsync(
            id,
            actorUserId,
            profile => NurseStatusMachine.EnsureCanSuspend(profile.Status),
            profile =>
            {
                profile.Status = NurseStatus.Suspended;
                profile.SuspensionReason = validatedReason;
            },
            "Admin.NurseSuspended",
            "NurseSuspended",
            $"Your nurse profile was suspended: {validatedReason}",
            ipAddress,
            cancellationToken);
    }

    public Task<AdminNurseDetailResponse> UnsuspendAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
        => TransitionAsync(
            id,
            actorUserId,
            profile => NurseStatusMachine.EnsureCanUnsuspend(profile.Status),
            profile =>
            {
                profile.Status = NurseStatus.Approved;
                profile.SuspensionReason = null;
            },
            "Admin.NurseUnsuspended",
            "NurseUnsuspended",
            "Your nurse profile has been reinstated.",
            ipAddress,
            cancellationToken);

    private async Task<AdminNurseDetailResponse> TransitionAsync(
        Guid id,
        Guid actorUserId,
        Action<NurseProfile> ensureTransition,
        Action<NurseProfile> applyTransition,
        string auditAction,
        string notificationType,
        string notificationBody,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var profile = await DetailQuery()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw NotFound();

        ensureTransition(profile);

        applyTransition(profile);
        profile.ReviewedByUserId = actorUserId;
        profile.ReviewedAt = clock.UtcNow;
        profile.UpdatedAt = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        if (profile.Status == NurseStatus.Approved)
        {
            await subscriptionService.ResolveEffectiveAsync(
                profile.Id,
                createFreeIfMissing: true,
                cancellationToken);
        }

        if (profile.Status == NurseStatus.Suspended)
        {
            await bookingService.FlagForNurseAsync(
                profile.Id,
                clock.UtcNow,
                cancellationToken);
        }

        await auditService.LogAsync(
            actorUserId,
            auditAction,
            nameof(NurseProfile),
            profile.Id,
            new
            {
                profile.Status,
                profile.RejectionReason,
                profile.SuspensionReason
            },
            ipAddress,
            cancellationToken);

        await notificationService.SendAsync(
            profile.UserId,
            notificationType,
            "Nurse profile update",
            notificationBody,
            new { NurseProfileId = profile.Id, Status = profile.Status.ToString() },
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await BuildDetailAsync(profile.Id, cancellationToken);
    }

    private async Task<AdminNurseDetailResponse> BuildDetailAsync(
        Guid profileId,
        CancellationToken cancellationToken)
    {
        var profile = await DetailQuery()
            .AsNoTracking()
            .SingleAsync(p => p.Id == profileId, cancellationToken);

        return ToDetail(profile);
    }

    private IQueryable<NurseProfile> DetailQuery()
        => db.NurseProfiles
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.Governorate)
            .Include(p => p.Documents)
            .ThenInclude(d => d.File)
            .Include(p => p.Services)
            .ThenInclude(s => s.Service)
            .Include(p => p.ServiceAreas)
            .ThenInclude(a => a.City)
            .Include(p => p.Rates)
            .Include(p => p.Availability);

    private static AdminNurseDetailResponse ToDetail(NurseProfile profile)
        => new()
        {
            Id = profile.Id,
            UserId = profile.UserId,
            FullName = profile.User.FullName,
            PhoneNumber = profile.User.PhoneNumber,
            Email = profile.User.Email,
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
            Documents = profile.Documents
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
                .ToList(),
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

    private static string ValidateReason(string? reason)
    {
        var errors = new ValidationCollector();
        var trimmed = reason?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            errors.Add("reason", "A reason is required.");
        }
        else if (trimmed.Length > 1000)
        {
            errors.Add("reason", "The reason must not exceed 1000 characters.");
        }

        errors.ThrowIfAny();

        return trimmed!;
    }

    private static BusinessException NotFound()
        => BusinessException.NotFound(
            "NURSE_NOT_FOUND",
            "The nurse profile was not found.");
}
