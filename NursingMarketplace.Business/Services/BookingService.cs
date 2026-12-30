using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class BookingService(
    ApplicationDbContext db,
    IClock clock,
    ISettingsService settings,
    INotificationService notificationService,
    ISettlementService settlementService,
    IRefundService refundService) : IBookingService
{
    private const int DefaultAutoConfirmHours = 24;

    private const int DefaultFreeCancelHours = 24;

    public async Task<PagedResponse<BookingSummaryResponse>> GetMineAsync(
        Guid userId,
        string role,
        BookingStatus? status,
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

        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        IQueryable<Booking> query = db.Bookings
            .AsNoTracking()
            .Include(b => b.NurseProfile)
            .ThenInclude(n => n.User)
            .Include(b => b.PatientProfile)
            .Include(b => b.City);

        if (string.Equals(role, AppRoles.Client, StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b => b.ClientUserId == userId);
        }
        else if (string.Equals(role, AppRoles.Nurse, StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b => b.NurseProfile.UserId == userId);
        }
        else
        {
            throw BusinessException.Forbidden(
                "BOOKING_FORBIDDEN",
                "Only clients and nurses can list their bookings.");
        }

        if (status is { } filterStatus)
        {
            query = query.Where(b => b.Status == filterStatus);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(b => b.StartAt)
            .ThenBy(b => b.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<BookingSummaryResponse>
        {
            Items = items.Select(ToSummary).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<BookingResponse> GetAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await BookingQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw BookingNotFound();

        var isAdmin = string.Equals(
            role,
            AppRoles.Admin,
            StringComparison.OrdinalIgnoreCase);
        var isParty = booking.ClientUserId == userId
            || booking.NurseProfile.UserId == userId;

        if (!isAdmin && !isParty)
        {
            throw BookingNotFound();
        }

        return ToResponse(booking);
    }

    public async Task<BookingResponse> StartAsync(
        Guid nurseUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await BookingQuery()
            .SingleOrDefaultAsync(
                b => b.Id == bookingId && b.NurseProfile.UserId == nurseUserId,
                cancellationToken)
            ?? throw BookingNotFound();

        BookingStatusMachine.EnsureCanStart(booking.Status);

        var now = clock.UtcNow;

        booking.Status = BookingStatus.InProgress;
        booking.StartedAt = now;
        booking.UpdatedAt = now;

        await SaveAsync(cancellationToken);

        await notificationService.SendAsync(
            booking.ClientUserId,
            "BookingStarted",
            "Booking started",
            "The nurse has marked your booking as started.",
            new { BookingId = booking.Id },
            cancellationToken);

        return ToResponse(booking);
    }

    public async Task<BookingResponse> ConfirmCompletionAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await BookingQuery()
            .SingleOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw BookingNotFound();

        var isClient = booking.ClientUserId == userId;
        var isNurse = booking.NurseProfile.UserId == userId;

        if (!isClient && !isNurse)
        {
            throw BookingNotFound();
        }

        BookingStatusMachine.EnsureCanConfirmCompletion(booking.Status);

        var now = clock.UtcNow;

        if (isClient)
        {
            booking.ClientConfirmedAt = now;
        }
        else
        {
            booking.NurseConfirmedAt = now;
        }

        var completed = isClient
            || (booking.ClientConfirmedAt is not null
                && booking.NurseConfirmedAt is not null);

        if (completed)
        {
            booking.Status = BookingStatus.Completed;
            booking.CompletedAt = now;
        }

        booking.UpdatedAt = now;

        await using (var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken))
        {
            await SaveAsync(cancellationToken);

            if (completed)
            {
                await settlementService.EnsureForBookingAsync(
                    booking.Id,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        if (completed)
        {
            var otherPartyUserId = isClient
                ? booking.NurseProfile.UserId
                : booking.ClientUserId;

            await notificationService.SendAsync(
                otherPartyUserId,
                "BookingCompleted",
                "Booking completed",
                "The booking has been completed.",
                new { BookingId = booking.Id },
                cancellationToken);
        }

        return ToResponse(booking);
    }

    public async Task<BookingResponse> CancelAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancelBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        var booking = await BookingQuery()
            .SingleOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw BookingNotFound();

        var isAdmin = string.Equals(
            role,
            AppRoles.Admin,
            StringComparison.OrdinalIgnoreCase);
        var isClient = booking.ClientUserId == userId;
        var isNurse = booking.NurseProfile.UserId == userId;

        if (!isAdmin && !isClient && !isNurse)
        {
            throw BookingNotFound();
        }

        var reason = ValidateReason(request.Reason);

        BookingStatusMachine.EnsureCanCancel(booking.Status, isAdmin);

        var now = clock.UtcNow;

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledByUserId = userId;
        booking.CancelReason = reason;
        booking.CancelledAt = now;
        booking.UpdatedAt = now;

        await SaveAsync(cancellationToken);

        var freeCancelHours = await settings.GetIntAsync(
            PlatformSettingKeys.BookingFreeCancelHours,
            DefaultFreeCancelHours,
            cancellationToken);

        if (freeCancelHours >= 0
            && now <= booking.StartAt.AddHours(-freeCancelHours))
        {
            await refundService.RefundForCancellationAsync(
                booking.Id,
                "Booking cancelled within the free cancellation window.",
                cancellationToken);
        }

        if (isAdmin)
        {
            await NotifyCancellationAsync(
                booking.ClientUserId,
                booking.Id,
                cancellationToken);
            await NotifyCancellationAsync(
                booking.NurseProfile.UserId,
                booking.Id,
                cancellationToken);
        }
        else
        {
            var otherPartyUserId = isClient
                ? booking.NurseProfile.UserId
                : booking.ClientUserId;

            await NotifyCancellationAsync(
                otherPartyUserId,
                booking.Id,
                cancellationToken);
        }

        return ToResponse(booking);
    }

    public async Task<IReadOnlyList<PatientDocumentResponse>> GetPatientDocumentsAsync(
        Guid nurseUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var patientProfileId = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId
                && b.NurseProfile.UserId == nurseUserId)
            .Select(b => (Guid?)b.PatientProfileId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw BookingNotFound();

        return await db.PatientDocuments
            .AsNoTracking()
            .Where(d => d.PatientProfileId == patientProfileId)
            .OrderByDescending(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(d => new PatientDocumentResponse
            {
                Id = d.Id,
                PatientProfileId = d.PatientProfileId,
                FileId = d.FileId,
                FileName = d.File.FileName,
                ContentType = d.File.ContentType,
                Title = d.Title,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResponse<FlaggedBookingResponse>> GetFlaggedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        var query = db.Bookings
            .AsNoTracking()
            .Where(b => b.IsFlaggedForReview);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(b => b.ClientUser)
            .Include(b => b.NurseProfile)
            .ThenInclude(n => n.User)
            .Include(b => b.PatientProfile)
            .OrderByDescending(b => b.StartAt)
            .ThenBy(b => b.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<FlaggedBookingResponse>
        {
            Items = items.Select(ToFlaggedResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<int> AutoConfirmDueAsync(
        CancellationToken cancellationToken = default)
    {
        var hours = await settings.GetIntAsync(
            PlatformSettingKeys.BookingAutoConfirmHours,
            DefaultAutoConfirmHours,
            cancellationToken);

        if (hours <= 0)
        {
            hours = DefaultAutoConfirmHours;
        }

        var now = clock.UtcNow;
        var cutoff = now.AddHours(-hours);

        var due = await db.Bookings
            .Include(b => b.NurseProfile)
            .Where(b => b.Status == BookingStatus.InProgress
                && b.EndAt <= cutoff)
            .ToListAsync(cancellationToken);

        if (due.Count == 0)
        {
            return 0;
        }

        await using (var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken))
        {
            foreach (var booking in due)
            {
                booking.Status = BookingStatus.Completed;
                booking.CompletedAt = now;
                booking.UpdatedAt = now;
            }

            await db.SaveChangesAsync(cancellationToken);

            foreach (var booking in due)
            {
                await settlementService.EnsureForBookingAsync(
                    booking.Id,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        foreach (var booking in due)
        {
            await notificationService.SendAsync(
                booking.ClientUserId,
                "BookingCompleted",
                "Booking completed",
                "The booking was completed automatically.",
                new { BookingId = booking.Id },
                cancellationToken);

            await notificationService.SendAsync(
                booking.NurseProfile.UserId,
                "BookingCompleted",
                "Booking completed",
                "The booking was completed automatically.",
                new { BookingId = booking.Id },
                cancellationToken);
        }

        return due.Count;
    }

    public async Task FlagForNurseAsync(
        Guid nurseProfileId,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        await db.Bookings
            .Where(b => b.NurseProfileId == nurseProfileId
                && (b.Status == BookingStatus.Confirmed
                    || b.Status == BookingStatus.InProgress)
                && b.EndAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(b => b.IsFlaggedForReview, true)
                    .SetProperty(b => b.UpdatedAt, (DateTime?)now),
                cancellationToken);
    }

    private IQueryable<Booking> BookingQuery()
        => db.Bookings
            .Include(b => b.ClientUser)
            .Include(b => b.NurseProfile)
            .ThenInclude(n => n.User)
            .Include(b => b.PatientProfile)
            .Include(b => b.City)
            .ThenInclude(c => c.Governorate)
            .Include(b => b.CareRequest)
            .ThenInclude(r => r.Specialty)
            .Include(b => b.CareRequest)
            .ThenInclude(r => r.Service);

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw BusinessException.Conflict(
                "BOOKING_CONFLICT",
                "The booking was changed by another request.");
        }
    }

    private Task NotifyCancellationAsync(
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
        => notificationService.SendAsync(
            userId,
            "BookingCancelled",
            "Booking cancelled",
            "The booking has been cancelled.",
            new { BookingId = bookingId },
            cancellationToken);

    private static string ValidateReason(string? reason)
    {
        var errors = new ValidationCollector();
        var trimmed = reason?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            errors.Add("reason", "A cancellation reason is required.");
        }
        else if (trimmed.Length > 1000)
        {
            errors.Add(
                "reason",
                "The cancellation reason must not exceed 1000 characters.");
        }

        errors.ThrowIfAny();

        return trimmed!;
    }

    private static BookingResponse ToResponse(Booking booking)
        => new()
        {
            Id = booking.Id,
            CareRequestId = booking.CareRequestId,
            OfferId = booking.OfferId,
            ClientUserId = booking.ClientUserId,
            ClientFullName = booking.ClientUser.FullName,
            NurseProfileId = booking.NurseProfileId,
            NurseUserId = booking.NurseProfile.UserId,
            NurseFullName = booking.NurseProfile.User.FullName,
            PatientProfileId = booking.PatientProfileId,
            PatientFullName = booking.PatientProfile.FullName,
            PatientGender = booking.PatientProfile.Gender,
            PatientBirthDate = booking.PatientProfile.BirthDate,
            PatientRelation = booking.PatientProfile.Relation,
            ServiceType = booking.ServiceType,
            SpecialtyId = booking.CareRequest.SpecialtyId,
            SpecialtyNameAr = booking.CareRequest.Specialty.NameAr,
            SpecialtyNameEn = booking.CareRequest.Specialty.NameEn,
            ServiceId = booking.CareRequest.ServiceId,
            ServiceNameAr = booking.CareRequest.Service?.NameAr,
            ServiceNameEn = booking.CareRequest.Service?.NameEn,
            Price = booking.Price,
            PricingUnit = booking.PricingUnit,
            StartAt = booking.StartAt,
            EndAt = booking.EndAt,
            AddressLine = booking.AddressLine,
            CityId = booking.CityId,
            CityNameAr = booking.City.NameAr,
            CityNameEn = booking.City.NameEn,
            GovernorateId = booking.City.GovernorateId,
            GovernorateNameAr = booking.City.Governorate.NameAr,
            GovernorateNameEn = booking.City.Governorate.NameEn,
            Status = booking.Status,
            StartedAt = booking.StartedAt,
            ClientConfirmedAt = booking.ClientConfirmedAt,
            NurseConfirmedAt = booking.NurseConfirmedAt,
            CompletedAt = booking.CompletedAt,
            CancelledByUserId = booking.CancelledByUserId,
            CancelReason = booking.CancelReason,
            CancelledAt = booking.CancelledAt,
            IsFlaggedForReview = booking.IsFlaggedForReview,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt
        };

    private static BookingSummaryResponse ToSummary(Booking booking)
        => new()
        {
            Id = booking.Id,
            CareRequestId = booking.CareRequestId,
            OfferId = booking.OfferId,
            ClientUserId = booking.ClientUserId,
            NurseProfileId = booking.NurseProfileId,
            NurseFullName = booking.NurseProfile.User.FullName,
            PatientProfileId = booking.PatientProfileId,
            PatientFullName = booking.PatientProfile.FullName,
            ServiceType = booking.ServiceType,
            Price = booking.Price,
            PricingUnit = booking.PricingUnit,
            StartAt = booking.StartAt,
            EndAt = booking.EndAt,
            CityId = booking.CityId,
            CityNameAr = booking.City.NameAr,
            CityNameEn = booking.City.NameEn,
            Status = booking.Status,
            IsFlaggedForReview = booking.IsFlaggedForReview,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt
        };

    private static FlaggedBookingResponse ToFlaggedResponse(Booking booking)
        => new()
        {
            Id = booking.Id,
            CareRequestId = booking.CareRequestId,
            OfferId = booking.OfferId,
            ClientUserId = booking.ClientUserId,
            ClientFullName = booking.ClientUser.FullName,
            NurseProfileId = booking.NurseProfileId,
            NurseFullName = booking.NurseProfile.User.FullName,
            PatientProfileId = booking.PatientProfileId,
            PatientFullName = booking.PatientProfile.FullName,
            ServiceType = booking.ServiceType,
            Price = booking.Price,
            PricingUnit = booking.PricingUnit,
            StartAt = booking.StartAt,
            EndAt = booking.EndAt,
            Status = booking.Status,
            IsFlaggedForReview = booking.IsFlaggedForReview,
            CancelReason = booking.CancelReason,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt
        };

    private static BusinessException BookingNotFound()
        => BusinessException.NotFound(
            "BOOKING_NOT_FOUND",
            "The booking was not found.");
}
