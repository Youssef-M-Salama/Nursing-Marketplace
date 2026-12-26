using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NewRequestNotifierService(
    ApplicationDbContext db,
    IClock clock,
    IEligibilityService eligibility,
    INotificationService notificationService) : INewRequestNotifierService
{
    public async Task<int> NotifyPendingAsync(
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var requests = await db.CareRequests
            .AsNoTracking()
            .Where(r => r.Status == RequestStatus.Open && r.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        if (requests.Count == 0)
        {
            return 0;
        }

        var nurses = await db.NurseProfiles
            .AsNoTracking()
            .Where(n => n.Status == NurseStatus.Approved)
            .ToListAsync(cancellationToken);

        if (nurses.Count == 0)
        {
            return 0;
        }

        var created = 0;

        foreach (var request in requests)
        {
            var requestId = request.Id.ToString();

            var alreadyNotified = (await db.Notifications
                    .AsNoTracking()
                    .Where(n => n.Type == NotificationTypes.NewRequest
                        && n.DataJson != null
                        && n.DataJson.Contains(requestId))
                    .Select(n => n.UserId)
                    .ToListAsync(cancellationToken))
                .ToHashSet();

            foreach (var nurse in nurses)
            {
                if (alreadyNotified.Contains(nurse.UserId))
                {
                    continue;
                }

                try
                {
                    eligibility.EnsureNurseCanServe(nurse, request);
                }
                catch (BusinessException)
                {
                    continue;
                }

                await notificationService.SendAsync(
                    nurse.UserId,
                    NotificationTypes.NewRequest,
                    "New care request",
                    "A new care request matches your specialty and area.",
                    new { CareRequestId = request.Id },
                    cancellationToken);

                alreadyNotified.Add(nurse.UserId);
                created++;
            }
        }

        return created;
    }
}
