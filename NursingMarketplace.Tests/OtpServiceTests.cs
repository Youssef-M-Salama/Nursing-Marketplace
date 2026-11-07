using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class OtpServiceTests
{
    [Fact]
    public async Task CreateAndValidate_MarksCodeAsUsed()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var otpService = scope.ServiceProvider.GetRequiredService<IOtpService>();
        var user = await AddUserAsync(scope, "+201000000001");

        var code = await otpService.CreateAsync(user, OtpPurpose.VerifyPhone);
        var validated = await otpService.ValidateAsync(
            user, OtpPurpose.VerifyPhone, code);

        Assert.Equal(6, code.Length);
        Assert.NotNull(validated.UsedAt);
        Assert.Equal(
            "OTP_NOT_FOUND",
            (await Assert.ThrowsAsync<BusinessException>(
                () => otpService.ValidateAsync(
                    user, OtpPurpose.VerifyPhone, code))).Code);
    }

    [Fact]
    public async Task WrongCode_IncrementsAttemptsUntilMax()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var otpService = scope.ServiceProvider.GetRequiredService<IOtpService>();
        var user = await AddUserAsync(scope, "+201000000002");

        var code = await otpService.CreateAsync(user, OtpPurpose.VerifyPhone);

        for (var i = 0; i < 5; i++)
        {
            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => otpService.ValidateAsync(
                    user, OtpPurpose.VerifyPhone, "000000"));

            Assert.Equal("OTP_INVALID", exception.Code);
        }

        var maxAttempts = await Assert.ThrowsAsync<BusinessException>(
            () => otpService.ValidateAsync(
                user, OtpPurpose.VerifyPhone, code));

        Assert.Equal("OTP_MAX_ATTEMPTS", maxAttempts.Code);
    }

    [Fact]
    public async Task Create_RespectsCooldown()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var otpService = scope.ServiceProvider.GetRequiredService<IOtpService>();
        var user = await AddUserAsync(scope, "+201000000003");

        await otpService.CreateAsync(user, OtpPurpose.VerifyPhone);

        var cooldown = await Assert.ThrowsAsync<BusinessException>(
            () => otpService.CreateAsync(user, OtpPurpose.VerifyPhone));

        Assert.Equal("OTP_COOLDOWN", cooldown.Code);
        Assert.Equal(429, cooldown.StatusCode);

        host.Clock.Advance(TimeSpan.FromSeconds(61));

        var code = await otpService.CreateAsync(user, OtpPurpose.VerifyPhone);
        Assert.Equal(6, code.Length);
    }

    [Fact]
    public async Task Validate_RejectsExpiredCode()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var otpService = scope.ServiceProvider.GetRequiredService<IOtpService>();
        var user = await AddUserAsync(scope, "+201000000004");

        var code = await otpService.CreateAsync(user, OtpPurpose.VerifyPhone);
        host.Clock.Advance(TimeSpan.FromMinutes(6));

        var expired = await Assert.ThrowsAsync<BusinessException>(
            () => otpService.ValidateAsync(
                user, OtpPurpose.VerifyPhone, code));

        Assert.Equal("OTP_EXPIRED", expired.Code);
    }

    private static async Task<ApplicationUser> AddUserAsync(
        IServiceScope scope,
        string phone)
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var user = new ApplicationUser
        {
            UserName = phone,
            PhoneNumber = phone,
            FullName = "OTP Test",
            PreferredLanguage = "ar",
            IsActive = true
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
