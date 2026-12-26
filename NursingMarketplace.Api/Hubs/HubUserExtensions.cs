using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace NursingMarketplace.Api.Hubs;

internal static class HubUserExtensions
{
    public static Guid? TryGetUserId(this ClaimsPrincipal? user)
    {
        var value = user?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user?.FindFirstValue("sub");

        return Guid.TryParse(value, out var id) ? id : null;
    }

    public static Guid RequireUserId(this ClaimsPrincipal? user)
        => user.TryGetUserId()
            ?? throw new HubException("Unauthorized.");
}
