using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Authorization;

public sealed class ApprovedNurseHandler(
    ApplicationDbContext db,
    ICurrentUser currentUser)
    : AuthorizationHandler<ApprovedNurseRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApprovedNurseRequirement requirement)
    {
        if (currentUser.UserId is not { } userId)
        {
            return;
        }

        var isApproved = await db.NurseProfiles
            .AsNoTracking()
            .AnyAsync(
                p => p.UserId == userId
                    && p.Status == NurseStatus.Approved);

        if (isApproved)
        {
            context.Succeed(requirement);
        }
    }
}
