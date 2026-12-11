using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Request;

namespace NursingMarketplace.Tests;

public sealed class CareRequestAuthorizationTests
{
    [Fact]
    public void RequestsController_RequiresClientRole()
    {
        var attribute = typeof(RequestsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppRoles.Client, attribute.Roles);
    }

    [Fact]
    public void NurseRequestsController_RequiresApprovedNursePolicy()
    {
        var attribute = typeof(NurseRequestsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.ApprovedNurse, attribute.Policy);
    }

    [Fact]
    public void NurseResponses_DoNotExposeAddressOrPatientName()
    {
        var summaryProperties = typeof(NurseCareRequestSummaryResponse)
            .GetProperties()
            .Select(p => p.Name)
            .ToList();

        var detailProperties = typeof(NurseCareRequestDetailResponse)
            .GetProperties()
            .Select(p => p.Name)
            .ToList();

        foreach (var properties in new[] { summaryProperties, detailProperties })
        {
            Assert.DoesNotContain("AddressLine", properties);
            Assert.DoesNotContain("PatientFullName", properties);
            Assert.DoesNotContain("Latitude", properties);
            Assert.DoesNotContain("Longitude", properties);
        }
    }
}
