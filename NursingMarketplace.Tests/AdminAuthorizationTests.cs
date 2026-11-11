using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class AdminAuthorizationTests
{
    [Theory]
    [InlineData(typeof(AdminAdminsController))]
    [InlineData(typeof(AdminUsersController))]
    [InlineData(typeof(AdminReferenceController))]
    [InlineData(typeof(AdminNursesController))]
    public void AdminControllers_RequireAdminPolicy(Type controllerType)
    {
        var attribute = controllerType
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.RequireAdmin, attribute.Policy);
    }

    [Fact]
    public void ReferenceController_IsAnonymous()
    {
        var attribute = typeof(ReferenceController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.Null(attribute);
    }

    [Fact]
    public void NursesController_IsAnonymous()
    {
        var attribute = typeof(NursesController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.Null(attribute);
    }

    [Fact]
    public void NurseProfileController_RequiresNurseRole()
    {
        var attribute = typeof(NurseProfileController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppRoles.Nurse, attribute.Roles);
    }

    [Fact]
    public void FilesController_RequiresAuthentication()
    {
        var attribute = typeof(FilesController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
    }
}
