using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class SubscriptionTestHelpers
{
    public static async Task<SubscriptionPlan> GetPlanAsync(
        TestHost host,
        string name)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.SubscriptionPlans
            .AsNoTracking()
            .SingleAsync(p => p.Name == name);
    }

    public static async Task<SubscriptionPlan> GetFreePlanAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.SubscriptionPlans
            .AsNoTracking()
            .SingleAsync(p => p.IsFree);
    }
}
