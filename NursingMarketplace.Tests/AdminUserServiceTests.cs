using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class AdminUserServiceTests
{
    [Fact]
    public async Task List_FiltersBySearchRoleAndActiveState()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminUserService>();

        await host.RegisterClientAsync("01000000001", "Alice Client");
        await host.RegisterClientAsync("01000000002", "Bob Client");

        var all = await admin.GetUsersAsync(new AdminUserQuery
        {
            Role = AppRoles.Client
        });

        Assert.Equal(2, all.Total);
        Assert.Equal(2, all.Items.Count);

        var searched = await admin.GetUsersAsync(new AdminUserQuery
        {
            Search = "alice"
        });

        Assert.Equal(1, searched.Total);
        Assert.Equal("Alice Client", searched.Items[0].FullName);
        Assert.Equal(AppRoles.Client, searched.Items[0].Role);

        var nurses = await admin.GetUsersAsync(new AdminUserQuery
        {
            Role = AppRoles.Nurse
        });

        Assert.Equal(0, nurses.Total);

        var paged = await admin.GetUsersAsync(new AdminUserQuery
        {
            Page = 2,
            PageSize = 1
        });

        Assert.Equal(2, paged.Total);
        Assert.Single(paged.Items);
        Assert.Equal(2, paged.Page);
        Assert.Equal(1, paged.PageSize);

        var invalidRole = await Assert.ThrowsAsync<BusinessException>(
            () => admin.GetUsersAsync(new AdminUserQuery { Role = "Owner" }));

        Assert.Equal("VALIDATION_ERROR", invalidRole.Code);
        Assert.Contains("role", invalidRole.Errors!.Keys);
    }

    [Fact]
    public async Task GetUser_ReturnsProfileAndHandlesMissingUser()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminUserService>();

        var userId = await host.RegisterClientAsync("01000000001", "Alice Client");

        var profile = await admin.GetUserAsync(userId);

        Assert.Equal(userId, profile.Id);
        Assert.Equal("Alice Client", profile.FullName);
        Assert.Equal(AppRoles.Client, profile.Role);

        var missing = await Assert.ThrowsAsync<BusinessException>(
            () => admin.GetUserAsync(Guid.NewGuid()));

        Assert.Equal("USER_NOT_FOUND", missing.Code);
        Assert.Equal(404, missing.StatusCode);
    }

    [Fact]
    public async Task Deactivate_RevokesTokensAndBlocksLogin()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var registration = await auth.RegisterAsync(new RegisterRequest
        {
            Role = AppRoles.Client,
            FullName = "Deactivated Client",
            Phone = "01000000001",
            Password = "password123"
        });

        await auth.VerifyOtpAsync(new VerifyOtpRequest
        {
            Phone = "+201000000001",
            Code = host.Sms.LastCode(),
            Purpose = OtpPurpose.VerifyPhone
        });

        var tokens = await auth.LoginAsync(new LoginRequest
        {
            PhoneOrEmail = "+201000000001",
            Password = "password123"
        }, null);

        var actorId = await host.RegisterClientAsync();

        var result = await admin.SetUserActiveAsync(
            registration.UserId, false, actorId, "127.0.0.1");

        Assert.False(result.IsActive);

        var storedTokens = await db.RefreshTokens
            .Where(t => t.UserId == registration.UserId)
            .ToListAsync();

        Assert.NotEmpty(storedTokens);
        Assert.All(storedTokens, token => Assert.NotNull(token.RevokedAt));

        var login = await Assert.ThrowsAsync<BusinessException>(
            () => auth.LoginAsync(new LoginRequest
            {
                PhoneOrEmail = "+201000000001",
                Password = "password123"
            }, null));

        Assert.Equal("ACCOUNT_INACTIVE", login.Code);
        Assert.Equal(403, login.StatusCode);

        var refresh = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RefreshAsync(new RefreshRequest
            {
                RefreshToken = tokens.RefreshToken
            }));

        Assert.Equal("REFRESH_TOKEN_REVOKED", refresh.Code);

        var audit = await db.AuditLogs.SingleAsync(
            a => a.Action == "Admin.UserDeactivated"
                && a.EntityId == registration.UserId);

        Assert.Equal(actorId, audit.ActorUserId);
    }

    [Fact]
    public async Task Deactivate_Self_IsForbidden()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var actorId = await host.RegisterClientAsync();

        var created = await admin.CreateAdminAsync(
            new CreateAdminRequest
            {
                FullName = "Admin User",
                Phone = "01000000050",
                Email = "admin50@example.com",
                Password = "password123"
            },
            actorId,
            null);

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => admin.SetUserActiveAsync(
                created.Id, false, created.Id, null));

        Assert.Equal("CANNOT_DEACTIVATE_SELF", exception.Code);
        Assert.Equal(403, exception.StatusCode);

        var stored = await db.Users.SingleAsync(u => u.Id == created.Id);
        Assert.True(stored.IsActive);
    }
}
