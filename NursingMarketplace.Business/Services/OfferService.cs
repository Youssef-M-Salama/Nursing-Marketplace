using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class OfferService(
    ApplicationDbContext db,
    IClock clock,
    IEligibilityService eligibility,
    IQuotaService quota,
    ISettingsService settings,
    INotificationService notificationService,
    IBookingService bookingService) : IOfferService
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> SubmitGates = new();

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> AcceptRequestGates = new();

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> AcceptNurseGates = new();

    public async Task<OfferResponse> SubmitAsync(
        Guid nurseUserId,
        Guid requestId,
        CreateOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        var fields = ValidateOffer(
            request.Price,
            request.PricingUnit,
            request.AvailabilityNote,
            request.Intro,
            request.Notes);

        var gate = SubmitGates.GetOrAdd(
            nurseUserId,
            _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken);

        try
        {
            var nurse = await RequireApprovedNurseAsync(
                nurseUserId,
                cancellationToken);

            await using var transaction = await db.Database.BeginTransactionAsync(
                cancellationToken);

            var careRequest = await db.CareRequests
                .SingleOrDefaultAsync(r => r.Id == requestId, cancellationToken)
                ?? throw RequestNotFound();

            eligibility.EnsureNurseCanServe(nurse, careRequest);

            var duplicate = await db.Offers.AnyAsync(
                o => o.CareRequestId == requestId
                    && o.NurseProfileId == nurse.Id
                    && o.Status == OfferStatus.Active,
                cancellationToken);

            if (duplicate)
            {
                throw DuplicateOffer();
            }

            var now = clock.UtcNow;

            var offer = new Offer
            {
                Id = Guid.CreateVersion7(),
                CareRequestId = careRequest.Id,
                NurseProfileId = nurse.Id,
                Price = fields.Price,
                PricingUnit = fields.PricingUnit,
                AvailabilityNote = fields.AvailabilityNote,
                Intro = fields.Intro,
                Notes = fields.Notes,
                Status = OfferStatus.Active,
                CreatedAt = now
            };

            db.Offers.Add(offer);
            await db.SaveChangesAsync(cancellationToken);

            await quota.ConsumeAsync(nurse.Id, offer.Id, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            await notificationService.OfferReceivedAsync(
                careRequest.ClientUserId,
                offer.Id,
                careRequest.Id,
                cancellationToken);

            return ToResponse(offer);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw DuplicateOffer();
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<OfferResponse> UpdateAsync(
        Guid nurseUserId,
        Guid offerId,
        UpdateOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        var fields = ValidateOffer(
            request.Price,
            request.PricingUnit,
            request.AvailabilityNote,
            request.Intro,
            request.Notes);

        var nurse = await RequireApprovedNurseAsync(
            nurseUserId,
            cancellationToken);

        var offer = await db.Offers
            .SingleOrDefaultAsync(
                o => o.Id == offerId && o.NurseProfileId == nurse.Id,
                cancellationToken)
            ?? throw OfferNotFound();

        if (offer.Status != OfferStatus.Active)
        {
            throw OfferNotActive();
        }

        offer.Price = fields.Price;
        offer.PricingUnit = fields.PricingUnit;
        offer.AvailabilityNote = fields.AvailabilityNote;
        offer.Intro = fields.Intro;
        offer.Notes = fields.Notes;
        offer.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return ToResponse(offer);
    }

    public async Task<MessageResponse> WithdrawAsync(
        Guid nurseUserId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var nurse = await RequireApprovedNurseAsync(
            nurseUserId,
            cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var offer = await db.Offers
            .SingleOrDefaultAsync(
                o => o.Id == offerId && o.NurseProfileId == nurse.Id,
                cancellationToken)
            ?? throw OfferNotFound();

        if (offer.Status != OfferStatus.Active)
        {
            throw OfferNotActive();
        }

        offer.Status = OfferStatus.Withdrawn;
        offer.UpdatedAt = clock.UtcNow;

        var refund = await settings.GetBoolAsync(
            PlatformSettingKeys.QuotaRefundOnWithdraw,
            false,
            cancellationToken);

        if (refund)
        {
            await db.OfferUsages
                .Where(u => u.OfferId == offer.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MessageResponse { Message = "Offer withdrawn." };
    }

    public async Task<PagedResponse<NurseOfferResponse>> GetMineAsync(
        Guid nurseUserId,
        OfferStatus? status,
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

        var nurse = await RequireApprovedNurseAsync(
            nurseUserId,
            cancellationToken);

        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        var query = db.Offers
            .AsNoTracking()
            .Where(o => o.NurseProfileId == nurse.Id);

        if (status is { } filterStatus)
        {
            query = query.Where(o => o.Status == filterStatus);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(o => o.CareRequest)
            .ThenInclude(r => r.Specialty)
            .Include(o => o.CareRequest)
            .ThenInclude(r => r.Service)
            .Include(o => o.CareRequest)
            .ThenInclude(r => r.City)
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<NurseOfferResponse>
        {
            Items = items.Select(ToNurseResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<PagedResponse<ClientOfferResponse>> GetForRequestAsync(
        Guid clientUserId,
        Guid requestId,
        OfferSort? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();

        if (sort is { } sortValue && !Enum.IsDefined(sortValue))
        {
            errors.Add("sort", "Sort is invalid.");
        }

        errors.ThrowIfAny();

        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        var ownsRequest = await db.CareRequests.AnyAsync(
            r => r.Id == requestId && r.ClientUserId == clientUserId,
            cancellationToken);

        if (!ownsRequest)
        {
            throw RequestNotFound();
        }

        IQueryable<Offer> query = db.Offers
            .AsNoTracking()
            .Where(o => o.CareRequestId == requestId)
            .Include(o => o.NurseProfile)
            .ThenInclude(n => n.User)
            .Include(o => o.NurseProfile)
            .ThenInclude(n => n.Specialty);

        query = (sort ?? OfferSort.Price) switch
        {
            OfferSort.Rating => query
                .OrderByDescending(o => o.NurseProfile.AverageRating)
                .ThenByDescending(o => o.NurseProfile.RatingCount)
                .ThenBy(o => o.CreatedAt)
                .ThenBy(o => o.Id),
            OfferSort.Experience => query
                .OrderByDescending(o => o.NurseProfile.ExperienceYears)
                .ThenBy(o => o.CreatedAt)
                .ThenBy(o => o.Id),
            _ => query
                .OrderBy(o => o.Price)
                .ThenBy(o => o.CreatedAt)
                .ThenBy(o => o.Id)
        };

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ClientOfferResponse>
        {
            Items = items.Select(ToClientResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<MessageResponse> RejectAsync(
        Guid clientUserId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var offer = await db.Offers
            .SingleOrDefaultAsync(
                o => o.Id == offerId
                    && o.CareRequest.ClientUserId == clientUserId,
                cancellationToken)
            ?? throw OfferNotFound();

        if (offer.Status != OfferStatus.Active)
        {
            throw OfferNotActive();
        }

        offer.Status = OfferStatus.Rejected;
        offer.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return new MessageResponse { Message = "Offer rejected." };
    }

    public async Task<BookingResponse> AcceptAsync(
        Guid clientUserId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var target = await db.Offers
            .AsNoTracking()
            .Where(o => o.Id == offerId)
            .Select(o => new { o.CareRequestId, o.NurseProfileId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw OfferNotFound();

        var requestGate = AcceptRequestGates.GetOrAdd(
            target.CareRequestId,
            _ => new SemaphoreSlim(1, 1));
        var nurseGate = AcceptNurseGates.GetOrAdd(
            target.NurseProfileId,
            _ => new SemaphoreSlim(1, 1));

        await requestGate.WaitAsync(cancellationToken);

        try
        {
            await nurseGate.WaitAsync(cancellationToken);

            try
            {
                return await AcceptCoreAsync(
                    clientUserId,
                    offerId,
                    cancellationToken);
            }
            finally
            {
                nurseGate.Release();
            }
        }
        finally
        {
            requestGate.Release();
        }
    }

    private async Task<BookingResponse> AcceptCoreAsync(
        Guid clientUserId,
        Guid offerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var offer = await db.Offers
            .Include(o => o.CareRequest)
            .Include(o => o.NurseProfile)
            .SingleOrDefaultAsync(o => o.Id == offerId, cancellationToken)
            ?? throw OfferNotFound();

        var request = offer.CareRequest;
        var nurse = offer.NurseProfile;

        if (request.ClientUserId != clientUserId)
        {
            throw OfferNotFound();
        }

        if (offer.Status != OfferStatus.Active)
        {
            throw OfferNotActive();
        }

        if (request.Status != RequestStatus.Open)
        {
            throw RequestClosed();
        }

        eligibility.EnsureNurseCanServe(nurse, request);

        if (nurse.Status == NurseStatus.Suspended)
        {
            throw BusinessException.Forbidden(
                "NURSE_NOT_APPROVED",
                "Only approved nurses can perform this action.");
        }

        var overlaps = await db.Bookings.AnyAsync(
            b => b.NurseProfileId == nurse.Id
                && b.Status != BookingStatus.Cancelled
                && b.StartAt < request.EndAt
                && b.EndAt > request.StartAt,
            cancellationToken);

        if (overlaps)
        {
            throw BusinessException.Conflict(
                "BOOKING_OVERLAP",
                "The nurse already has an overlapping booking.");
        }

        var now = clock.UtcNow;

        var booking = new Booking
        {
            Id = Guid.CreateVersion7(),
            CareRequestId = request.Id,
            OfferId = offer.Id,
            ClientUserId = request.ClientUserId,
            NurseProfileId = nurse.Id,
            PatientProfileId = request.PatientProfileId,
            ServiceType = request.ServiceType,
            Price = offer.Price,
            PricingUnit = offer.PricingUnit,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            AddressLine = request.AddressLine,
            CityId = request.CityId,
            Status = BookingStatus.Confirmed,
            IsFlaggedForReview = false,
            CreatedAt = now
        };

        db.Bookings.Add(booking);

        offer.Status = OfferStatus.Accepted;
        offer.UpdatedAt = now;

        request.Status = RequestStatus.Booked;
        request.UpdatedAt = now;

        var otherOffers = await db.Offers
            .Include(o => o.NurseProfile)
            .Where(o => o.CareRequestId == request.Id
                && o.Id != offer.Id
                && o.Status == OfferStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var otherOffer in otherOffers)
        {
            otherOffer.Status = OfferStatus.Closed;
            otherOffer.UpdatedAt = now;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw RequestClosed();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw RequestClosed();
        }

        await notificationService.SendAsync(
            nurse.UserId,
            "OfferAccepted",
            "Offer accepted",
            "Your offer has been accepted.",
            new
            {
                BookingId = booking.Id,
                CareRequestId = request.Id,
                OfferId = offer.Id
            },
            cancellationToken);

        foreach (var otherOffer in otherOffers)
        {
            await notificationService.SendAsync(
                otherOffer.NurseProfile.UserId,
                "OfferClosed",
                "Offer closed",
                "The care request has been booked with another nurse.",
                new
                {
                    OfferId = otherOffer.Id,
                    CareRequestId = request.Id
                },
                cancellationToken);
        }

        return await bookingService.GetAsync(
            clientUserId,
            AppRoles.Client,
            booking.Id,
            cancellationToken);
    }

    private async Task<NurseProfile> RequireApprovedNurseAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken)
    {
        var nurse = await db.NurseProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.UserId == nurseUserId,
                cancellationToken);

        if (nurse is null || nurse.Status != NurseStatus.Approved)
        {
            throw BusinessException.Forbidden(
                "NURSE_NOT_APPROVED",
                "Only approved nurses can perform this action.");
        }

        return nurse;
    }

    private static ValidatedOffer ValidateOffer(
        decimal price,
        PricingUnit? pricingUnit,
        string? availabilityNote,
        string? intro,
        string? notes)
    {
        var errors = new ValidationCollector();

        if (price <= 0)
        {
            errors.Add("price", "Price must be greater than zero.");
        }

        if (pricingUnit is null || !Enum.IsDefined(pricingUnit.Value))
        {
            errors.Add("pricingUnit", "Pricing unit is required.");
        }

        var availability = RequestValidator.OptionalText(
            availabilityNote,
            errors,
            "availabilityNote",
            500);

        var introText = RequestValidator.OptionalText(
            intro,
            errors,
            "intro",
            1000);

        var notesText = RequestValidator.OptionalText(
            notes,
            errors,
            "notes",
            1000);

        errors.ThrowIfAny();

        return new ValidatedOffer(
            price,
            pricingUnit ?? default,
            availability,
            introText,
            notesText);
    }

    private static OfferResponse ToResponse(Offer offer)
        => new()
        {
            Id = offer.Id,
            CareRequestId = offer.CareRequestId,
            NurseProfileId = offer.NurseProfileId,
            Price = offer.Price,
            PricingUnit = offer.PricingUnit,
            AvailabilityNote = offer.AvailabilityNote,
            Intro = offer.Intro,
            Notes = offer.Notes,
            Status = offer.Status,
            CreatedAt = offer.CreatedAt,
            UpdatedAt = offer.UpdatedAt
        };

    private static NurseOfferResponse ToNurseResponse(Offer offer)
        => new()
        {
            Id = offer.Id,
            CareRequestId = offer.CareRequestId,
            NurseProfileId = offer.NurseProfileId,
            Price = offer.Price,
            PricingUnit = offer.PricingUnit,
            AvailabilityNote = offer.AvailabilityNote,
            Intro = offer.Intro,
            Notes = offer.Notes,
            Status = offer.Status,
            ServiceType = offer.CareRequest.ServiceType,
            SpecialtyId = offer.CareRequest.SpecialtyId,
            SpecialtyNameAr = offer.CareRequest.Specialty.NameAr,
            SpecialtyNameEn = offer.CareRequest.Specialty.NameEn,
            ServiceId = offer.CareRequest.ServiceId,
            ServiceNameAr = offer.CareRequest.Service?.NameAr,
            ServiceNameEn = offer.CareRequest.Service?.NameEn,
            CityId = offer.CareRequest.CityId,
            CityNameAr = offer.CareRequest.City.NameAr,
            CityNameEn = offer.CareRequest.City.NameEn,
            StartAt = offer.CareRequest.StartAt,
            EndAt = offer.CareRequest.EndAt,
            Budget = offer.CareRequest.Budget,
            CareRequestStatus = offer.CareRequest.Status,
            ExpiresAt = offer.CareRequest.ExpiresAt,
            CreatedAt = offer.CreatedAt,
            UpdatedAt = offer.UpdatedAt
        };

    private static ClientOfferResponse ToClientResponse(Offer offer)
        => new()
        {
            Id = offer.Id,
            CareRequestId = offer.CareRequestId,
            NurseProfileId = offer.NurseProfileId,
            NurseFullName = offer.NurseProfile.User.FullName,
            Price = offer.Price,
            PricingUnit = offer.PricingUnit,
            AvailabilityNote = offer.AvailabilityNote,
            Intro = offer.Intro,
            Notes = offer.Notes,
            Status = offer.Status,
            NurseAverageRating = offer.NurseProfile.AverageRating,
            NurseRatingCount = offer.NurseProfile.RatingCount,
            NurseExperienceYears = offer.NurseProfile.ExperienceYears,
            SpecialtyId = offer.NurseProfile.SpecialtyId,
            SpecialtyNameAr = offer.NurseProfile.Specialty.NameAr,
            SpecialtyNameEn = offer.NurseProfile.Specialty.NameEn,
            CreatedAt = offer.CreatedAt,
            UpdatedAt = offer.UpdatedAt
        };

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            var sqlState = current.GetType()
                .GetProperty("SqlState")
                ?.GetValue(current) as string;

            if (sqlState == "23505"
                || current.Message.Contains(
                    "duplicate key",
                    StringComparison.OrdinalIgnoreCase)
                || current.Message.Contains(
                    "unique constraint",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static BusinessException DuplicateOffer()
        => BusinessException.Conflict(
            "OFFER_DUPLICATE",
            "The nurse already has an active offer on this care request.");

    private static BusinessException OfferNotFound()
        => BusinessException.NotFound(
            "OFFER_NOT_FOUND",
            "The offer was not found.");

    private static BusinessException OfferNotActive()
        => BusinessException.Conflict(
            "OFFER_NOT_ACTIVE",
            "Only active offers can be changed.");

    private static BusinessException RequestNotFound()
        => BusinessException.NotFound(
            "REQUEST_NOT_FOUND",
            "The care request was not found.");

    private static BusinessException RequestClosed()
        => BusinessException.Conflict(
            "REQUEST_CLOSED",
            "The care request is no longer open.");

    private sealed record ValidatedOffer(
        decimal Price,
        PricingUnit PricingUnit,
        string? AvailabilityNote,
        string? Intro,
        string? Notes);
}
