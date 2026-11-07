using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterVerifyAndLogin_Succeeds()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var registration = await auth.RegisterAsync(
            NewRegistration("01000000001", "client@example.com"));

        Assert.True(registration.OtpSent);
        Assert.NotEqual(Guid.Empty, registration.UserId);

        var unverified = await Assert.ThrowsAsync<BusinessException>(
            () => auth.LoginAsync(
                new LoginRequest
                {
                    PhoneOrEmail = "+201000000001",
                    Password = "password123"
                },
                null));

        Assert.Equal("ACCOUNT_NOT_VERIFIED", unverified.Code);
        Assert.Equal(403, unverified.StatusCode);

        await VerifyPhoneAsync(auth, host, "+201000000001");

        var tokens = await auth.LoginAsync(
            new LoginRequest
            {
                PhoneOrEmail = "client@example.com",
                Password = "password123"
            },
            "127.0.0.1");

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
        Assert.True(tokens.AccessTokenExpiresAt > host.Clock.UtcNow);
    }

    [Fact]
    public async Task Register_RejectsDuplicatePhoneAndEmail()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.RegisterAsync(NewRegistration("01000000001", "first@example.com"));

        var duplicatePhone = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RegisterAsync(
                NewRegistration("01000000001", "other@example.com")));

        Assert.Equal("USER_EXISTS", duplicatePhone.Code);
        Assert.Equal(409, duplicatePhone.StatusCode);

        var duplicateEmail = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RegisterAsync(
                NewRegistration("01000000002", "first@example.com")));

        Assert.Equal("USER_EXISTS", duplicateEmail.Code);
        Assert.Equal(409, duplicateEmail.StatusCode);
    }

    [Fact]
    public async Task Login_LocksAccountAfterRepeatedFailures()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.RegisterAsync(NewRegistration("01000000001"));
        await VerifyPhoneAsync(auth, host, "+201000000001");

        for (var i = 0; i < 4; i++)
        {
            var failed = await Assert.ThrowsAsync<BusinessException>(
                () => auth.LoginAsync(
                    new LoginRequest
                    {
                        PhoneOrEmail = "+201000000001",
                        Password = "wrong-password"
                    },
                    null));

            Assert.Equal("INVALID_CREDENTIALS", failed.Code);
        }

        var locked = await Assert.ThrowsAsync<BusinessException>(
            () => auth.LoginAsync(
                new LoginRequest
                {
                    PhoneOrEmail = "+201000000001",
                    Password = "wrong-password"
                },
                null));

        Assert.Equal("ACCOUNT_LOCKED", locked.Code);
        Assert.Equal(423, locked.StatusCode);

        var stillLocked = await Assert.ThrowsAsync<BusinessException>(
            () => auth.LoginAsync(
                new LoginRequest
                {
                    PhoneOrEmail = "+201000000001",
                    Password = "password123"
                },
                null));

        Assert.Equal("ACCOUNT_LOCKED", stillLocked.Code);
    }

    [Fact]
    public async Task Refresh_RotatesAndDetectsReuse()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.RegisterAsync(NewRegistration("01000000001"));
        await VerifyPhoneAsync(auth, host, "+201000000001");

        var login = await auth.LoginAsync(
            new LoginRequest
            {
                PhoneOrEmail = "+201000000001",
                Password = "password123"
            },
            null);

        var refreshed = await auth.RefreshAsync(
            new RefreshRequest { RefreshToken = login.RefreshToken });

        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(refreshed.AccessToken));

        var reused = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RefreshAsync(
                new RefreshRequest { RefreshToken = login.RefreshToken }));

        Assert.Equal("REFRESH_TOKEN_REVOKED", reused.Code);

        var afterRevocation = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RefreshAsync(
                new RefreshRequest { RefreshToken = refreshed.RefreshToken }));

        Assert.Equal("REFRESH_TOKEN_REVOKED", afterRevocation.Code);
    }

    [Fact]
    public async Task ResetPassword_ChangesPasswordAndRevokesTokens()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.RegisterAsync(NewRegistration("01000000001"));
        await VerifyPhoneAsync(auth, host, "+201000000001");

        var login = await auth.LoginAsync(
            new LoginRequest
            {
                PhoneOrEmail = "+201000000001",
                Password = "password123"
            },
            null);

        host.Clock.Advance(TimeSpan.FromSeconds(61));
        await auth.ForgotPasswordAsync(
            new ForgotPasswordRequest { Phone = "+201000000001" });

        var reset = new ResetPasswordRequest
        {
            Phone = "+201000000001",
            Code = host.Sms.LastCode(),
            NewPassword = "newpassword123"
        };

        await auth.ResetPasswordAsync(reset, null);

        var oldPassword = await Assert.ThrowsAsync<BusinessException>(
            () => auth.LoginAsync(
                new LoginRequest
                {
                    PhoneOrEmail = "+201000000001",
                    Password = "password123"
                },
                null));

        Assert.Equal("INVALID_CREDENTIALS", oldPassword.Code);

        var newPassword = await auth.LoginAsync(
            new LoginRequest
            {
                PhoneOrEmail = "+201000000001",
                Password = "newpassword123"
            },
            null);

        Assert.False(string.IsNullOrWhiteSpace(newPassword.AccessToken));

        var revoked = await Assert.ThrowsAsync<BusinessException>(
            () => auth.RefreshAsync(
                new RefreshRequest { RefreshToken = login.RefreshToken }));

        Assert.Equal("REFRESH_TOKEN_REVOKED", revoked.Code);
    }

    [Fact]
    public async Task AccountUpdate_PreservesEmailAndRequiresVerificationWhenChanged()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var account = scope.ServiceProvider.GetRequiredService<IAccountService>();

        var registration = await auth.RegisterAsync(
            NewRegistration("01000000001", "client@example.com"));

        await VerifyPhoneAsync(auth, host, "+201000000001");

        var unchanged = await account.UpdateMeAsync(
            registration.UserId,
            new UpdateProfileRequest
            {
                FullName = "Updated Name",
                PreferredLanguage = "en"
            });

        Assert.Equal("client@example.com", unchanged.Email);
        Assert.Equal("Updated Name", unchanged.FullName);
        Assert.Equal("en", unchanged.PreferredLanguage);

        var cleared = await account.UpdateMeAsync(
            registration.UserId,
            new UpdateProfileRequest
            {
                FullName = "Updated Name",
                Email = string.Empty
            });

        Assert.Null(cleared.Email);

        var changed = await account.UpdateMeAsync(
            registration.UserId,
            new UpdateProfileRequest
            {
                FullName = "Updated Name",
                Email = "new@example.com"
            });

        Assert.Equal("new@example.com", changed.Email);
        Assert.False(changed.IsEmailVerified);

        var code = host.Sms.LastCode();
        await auth.VerifyOtpAsync(
            new VerifyOtpRequest
            {
                Phone = "+201000000001",
                Code = code,
                Purpose = OtpPurpose.VerifyEmail
            });

        var verified = await account.GetMeAsync(registration.UserId);
        Assert.True(verified.IsEmailVerified);
    }

    [Fact]
    public async Task AccountUpdate_RejectsEmailTakenByAnotherUser()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var account = scope.ServiceProvider.GetRequiredService<IAccountService>();

        var first = await auth.RegisterAsync(
            NewRegistration("01000000001", "first@example.com"));
        await auth.RegisterAsync(
            NewRegistration("01000000002", "second@example.com"));

        var conflict = await Assert.ThrowsAsync<BusinessException>(
            () => account.UpdateMeAsync(
                first.UserId,
                new UpdateProfileRequest
                {
                    FullName = "First",
                    Email = "second@example.com"
                }));

        Assert.Equal("USER_EXISTS", conflict.Code);
        Assert.Equal(409, conflict.StatusCode);
    }

    [Fact]
    public async Task CreateAdmin_CreatesVerifiedAdmin()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admins = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var actor = await auth.RegisterAsync(NewRegistration("01000000001"));

        var admin = await admins.CreateAdminAsync(
            new CreateAdminRequest
            {
                FullName = "Admin User",
                Phone = "+201000000009",
                Email = "admin@example.com",
                Password = "password123"
            },
            actor.UserId,
            "127.0.0.1");

        Assert.Equal("Admin", admin.Role);
        Assert.True(admin.IsPhoneVerified);
        Assert.True(admin.IsEmailVerified);

        var login = await auth.LoginAsync(
            new LoginRequest
            {
                PhoneOrEmail = "admin@example.com",
                Password = "password123"
            },
            null);

        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
    }

    private static RegisterRequest NewRegistration(
        string phone,
        string? email = null)
        => new()
        {
            Role = AppRoles.Client,
            FullName = "Test User",
            Phone = phone,
            Email = email,
            Password = "password123"
        };

    private static async Task VerifyPhoneAsync(
        IAuthService auth,
        TestHost host,
        string phone)
    {
        await auth.VerifyOtpAsync(
            new VerifyOtpRequest
            {
                Phone = phone,
                Code = host.Sms.LastCode(),
                Purpose = OtpPurpose.VerifyPhone
            });
    }
}
