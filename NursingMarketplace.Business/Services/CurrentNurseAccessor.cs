using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class CurrentNurseAccessor(
    ApplicationDbContext db,
    ICurrentUser currentUser) : ICurrentNurseAccessor
{
    public async Task<NurseProfile?> GetProfileAsync(
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return null;
        }

        return await db.NurseProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.UserId == userId,
                cancellationToken);
    }

    public async Task<NurseProfile> RequireApprovedAsync(
        CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);

        if (profile is null || profile.Status != NurseStatus.Approved)
        {
            throw BusinessException.Forbidden(
                "NURSE_NOT_APPROVED",
                "Only approved nurses can perform this action.");
        }

        return profile;
    }
}
