using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class SettlementService(
    ApplicationDbContext db,
    IClock clock,
    ISettingsService settings,
    IAuditService auditService) : ISettlementService
{
    public async Task EnsureForBookingAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var exists = await db.Settlements
            .AnyAsync(s => s.BookingId == bookingId, cancellationToken);

        if (exists)
        {
            return;
        }

        var booking = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new
            {
                b.Id,
                b.NurseProfileId,
                b.Price
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (booking is null)
        {
            return;
        }

        var commissionPercent = await settings.GetDecimalAsync(
            PlatformSettingKeys.CommissionPercent,
            0m,
            cancellationToken);

        commissionPercent = Money.Round(commissionPercent);

        var gross = Money.Round(booking.Price);
        var commission = Money.Round(gross * commissionPercent / 100m);
        var net = Money.Round(gross - commission);

        db.Settlements.Add(new Settlement
        {
            BookingId = booking.Id,
            NurseProfileId = booking.NurseProfileId,
            GrossAmount = gross,
            CommissionPercent = commissionPercent,
            CommissionAmount = commission,
            NetAmount = net,
            Status = SettlementStatus.Pending,
            CreatedAt = clock.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<SettlementResponse>> GetAsync(
        SettlementStatus? status,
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

        var query = db.Settlements
            .AsNoTracking()
            .Include(s => s.NurseProfile)
            .ThenInclude(n => n.User)
            .AsQueryable();

        if (status is { } filterStatus)
        {
            query = query.Where(s => s.Status == filterStatus);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .ThenBy(s => s.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<SettlementResponse>
        {
            Items = items.Select(ToResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<SettlementResponse> MarkPaidAsync(
        Guid id,
        MarkSettlementPaidRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var payoutReference = ValidatePayoutReference(request.PayoutReference);

        var settlement = await db.Settlements
            .Include(s => s.NurseProfile)
            .ThenInclude(n => n.User)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "SETTLEMENT_NOT_FOUND",
                "The settlement was not found.");

        if (settlement.Status != SettlementStatus.Pending)
        {
            throw BusinessException.Conflict(
                "SETTLEMENT_ALREADY_PAID",
                "The settlement has already been marked as paid.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        settlement.Status = SettlementStatus.Paid;
        settlement.PaidAt = clock.UtcNow;
        settlement.PayoutReference = payoutReference;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SettlementMarkedPaid",
            nameof(Settlement),
            settlement.Id,
            new
            {
                settlement.Id,
                settlement.BookingId,
                settlement.NurseProfileId,
                settlement.NetAmount,
                settlement.PayoutReference
            },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToResponse(settlement);
    }

    private static string ValidatePayoutReference(string? value)
    {
        var errors = new ValidationCollector();

        var reference = RequestValidator.RequiredName(
            value,
            errors,
            "payoutReference",
            200);

        errors.ThrowIfAny();

        return reference;
    }

    private static SettlementResponse ToResponse(Settlement settlement)
        => new()
        {
            Id = settlement.Id,
            BookingId = settlement.BookingId,
            NurseProfileId = settlement.NurseProfileId,
            NurseFullName = settlement.NurseProfile.User.FullName,
            GrossAmount = settlement.GrossAmount,
            CommissionPercent = settlement.CommissionPercent,
            CommissionAmount = settlement.CommissionAmount,
            NetAmount = settlement.NetAmount,
            Status = settlement.Status,
            PaidAt = settlement.PaidAt,
            PayoutReference = settlement.PayoutReference,
            CreatedAt = settlement.CreatedAt
        };
}
