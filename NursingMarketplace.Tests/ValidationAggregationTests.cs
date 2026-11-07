using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class ValidationAggregationTests
{
    [Fact]
    public async Task Register_ReturnsEveryFieldErrorAtOnce()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RegisterAsync(new RegisterRequest
            {
                Role = "Admin",
                FullName = " ",
                Phone = "123",
                Email = "not-an-email",
                Password = "short",
                PreferredLanguage = "fr"
            }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Equal(400, exception.StatusCode);
        Assert.NotNull(exception.Errors);

        Assert.Equal(
            new[]
            {
                "role",
                "fullName",
                "phone",
                "email",
                "preferredLanguage",
                "password"
            }.OrderBy(key => key),
            exception.Errors.Keys.OrderBy(key => key));
    }

    [Fact]
    public async Task Register_ReturnsBothDuplicateFieldsAtOnce()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.RegisterAsync(new RegisterRequest
        {
            Role = AppRoles.Client,
            FullName = "First User",
            Phone = "01000000001",
            Email = "first@example.com",
            Password = "password123"
        });

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RegisterAsync(new RegisterRequest
            {
                Role = AppRoles.Client,
                FullName = "Second User",
                Phone = "01000000001",
                Email = "first@example.com",
                Password = "password123"
            }));

        Assert.Equal("USER_EXISTS", exception.Code);
        Assert.Equal(409, exception.StatusCode);
        Assert.NotNull(exception.Errors);
        Assert.Contains("phone", exception.Errors.Keys);
        Assert.Contains("email", exception.Errors.Keys);
    }

    [Fact]
    public async Task AccountUpdate_ReturnsEveryFieldErrorAtOnce()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var account = scope.ServiceProvider.GetRequiredService<IAccountService>();

        var registration = await auth.RegisterAsync(new RegisterRequest
        {
            Role = AppRoles.Client,
            FullName = "Test User",
            Phone = "01000000001",
            Password = "password123"
        });

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => account.UpdateMeAsync(
                registration.UserId,
                new UpdateProfileRequest
                {
                    FullName = "",
                    Email = "bad",
                    PreferredLanguage = "fr"
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Equal(
            new[] { "fullName", "email", "preferredLanguage" }.OrderBy(key => key),
            exception.Errors.Keys.OrderBy(key => key));
    }

    [Fact]
    public async Task CreateAdmin_ReturnsEveryFieldErrorAtOnce()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admins = scope.ServiceProvider.GetRequiredService<IAdminUserService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => admins.CreateAdminAsync(
                new CreateAdminRequest
                {
                    FullName = "",
                    Phone = "123",
                    Email = "bad",
                    Password = "short"
                },
                Guid.NewGuid(),
                null));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Equal(
            new[] { "fullName", "phone", "email", "password" }.OrderBy(key => key),
            exception.Errors.Keys.OrderBy(key => key));
    }

    [Fact]
    public async Task ResetPassword_ReturnsEveryFieldErrorAtOnce()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => auth.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Phone = "123",
                    Code = "abc",
                    NewPassword = "short"
                },
                null));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Equal(
            new[] { "phone", "code", "newPassword" }.OrderBy(key => key),
            exception.Errors.Keys.OrderBy(key => key));
    }
}
