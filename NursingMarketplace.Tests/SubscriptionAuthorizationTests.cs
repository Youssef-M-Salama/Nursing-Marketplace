using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class SubscriptionAuthorizationTests
{
    [Fact]
    public void AdminPlansController_RequiresAdminPolicy()
    {
        var attribute = typeof(AdminPlansController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.RequireAdmin, attribute.Policy);
    }

    [Fact]
    public void SubscriptionsController_RequiresApprovedNursePolicy()
    {
        var attribute = typeof(SubscriptionsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.ApprovedNurse, attribute.Policy);
    }
}
