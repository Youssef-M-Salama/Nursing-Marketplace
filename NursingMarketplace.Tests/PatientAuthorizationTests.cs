using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class PatientAuthorizationTests
{
    [Fact]
    public void PatientsController_RequiresClientRole()
    {
        var attribute = typeof(PatientsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppRoles.Client, attribute.Roles);
    }
}
