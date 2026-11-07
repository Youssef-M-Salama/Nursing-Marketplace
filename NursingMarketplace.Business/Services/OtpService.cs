using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class OtpService(
    ApplicationDbContext db,
    IClock clock,
    IOptions<OtpOptions> options,
    IConfiguration configuration) : IOtpService
{
    private readonly OtpOptions _options = options.Value;

    private string HashKey =>
        !string.IsNullOrWhiteSpace(_options.HashKey)
            ? _options.HashKey
            : configuration["Jwt:Key"]
              ?? throw new InvalidOperationException("OTP hash key is not configured.");

    public async Task<string> CreateAsync(
        ApplicationUser user,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var latest = await db.OtpCodes
            .Where(o => o.UserId == user.Id
                        && o.Purpose == purpose
                        && o.UsedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is not null
            && latest.CreatedAt.AddSeconds(_options.ResendCooldownSeconds) > now)
        {
            throw BusinessException.TooManyRequests(
                "OTP_COOLDOWN",
                "Please wait before requesting another code.");
        }

        var code = TokenHasher.GenerateOtp();

        db.OtpCodes.Add(new OtpCode
        {
            UserId = user.Id,
            Purpose = purpose,
            CodeHash = TokenHasher.HmacSha256(code, HashKey),
            ExpiresAt = now.AddMinutes(_options.ExpiryMinutes),
            CreatedAt = now
        });

        await db.SaveChangesAsync(cancellationToken);

        return code;
    }

    public async Task<OtpCode> ValidateAsync(
        ApplicationUser user,
        OtpPurpose purpose,
        string code,
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var otp = await db.OtpCodes
            .Where(o => o.UserId == user.Id
                        && o.Purpose == purpose
                        && o.UsedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null)
        {
            throw new BusinessException(
                "OTP_NOT_FOUND",
                "No active verification code was found.");
        }

        if (otp.ExpiresAt <= now)
        {
            throw new BusinessException(
                "OTP_EXPIRED",
                "The verification code has expired.");
        }

        if (otp.Attempts >= _options.MaxAttempts)
        {
            throw new BusinessException(
                "OTP_MAX_ATTEMPTS",
                "The verification code is no longer valid. Request a new one.");
        }

        var hash = TokenHasher.HmacSha256(code, HashKey);

        if (!string.Equals(hash, otp.CodeHash, StringComparison.Ordinal))
        {
            otp.Attempts++;
            await db.SaveChangesAsync(cancellationToken);

            throw new BusinessException(
                "OTP_INVALID",
                "The verification code is incorrect.");
        }

        otp.UsedAt = now;
        await db.SaveChangesAsync(cancellationToken);

        return otp;
    }

    public async Task InvalidateActiveAsync(
        Guid userId,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var active = await db.OtpCodes
            .Where(o => o.UserId == userId
                        && o.Purpose == purpose
                        && o.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var otp in active)
        {
            otp.UsedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
