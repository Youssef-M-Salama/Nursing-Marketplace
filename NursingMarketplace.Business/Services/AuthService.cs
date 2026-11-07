using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AuthService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer lookupNormalizer,
    IOtpService otpService,
    ITokenService tokenService,
    ISmsSender smsSender,
    IAuditService auditService,
    IClock clock,
    IOptions<OtpOptions> otpOptions) : IAuthService
{
    private readonly OtpOptions _otpOptions = otpOptions.Value;

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var role = RequestValidator.RegistrationRole(request.Role, errors);
        var fullName = RequestValidator.FullName(request.FullName, errors);
        var phone = RequestValidator.Phone(request.Phone, errors);
        var email = RequestValidator.OptionalEmail(request.Email, errors);
        var language = RequestValidator.Language(
            request.PreferredLanguage, errors);
        RequestValidator.Password(request.Password, errors);
        errors.ThrowIfAny();

        var conflicts = new ValidationCollector();

        if (await db.Users.AnyAsync(
                u => u.PhoneNumber == phone, cancellationToken))
        {
            conflicts.Add(
                "phone",
                "An account with this phone number already exists.");
        }

        if (email is not null)
        {
            var normalizedEmail = lookupNormalizer.NormalizeEmail(email);

            if (await db.Users.AnyAsync(
                    u => u.NormalizedEmail == normalizedEmail,
                    cancellationToken))
            {
                conflicts.Add(
                    "email",
                    "An account with this email address already exists.");
            }
        }

        if (conflicts.HasErrors)
        {
            throw new BusinessException(
                "USER_EXISTS",
                "An account with these details already exists.",
                409,
                conflicts.ToDictionary());
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = phone,
            Email = email,
            FullName = fullName,
            PhoneNumber = phone,
            PhoneNumberConfirmed = false,
            EmailConfirmed = false,
            IsActive = true,
            PreferredLanguage = language
        };

        IdentityResult createResult;

        try
        {
            createResult = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException)
        {
            throw BusinessException.Conflict(
                "USER_EXISTS",
                "An account with these details already exists.");
        }

        if (!createResult.Succeeded)
        {
            throw IdentityFailure(createResult, "USER_CREATE_FAILED");
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            throw IdentityFailure(roleResult, "USER_ROLE_FAILED");
        }

        var code = await otpService.CreateAsync(
            user, OtpPurpose.VerifyPhone, cancellationToken);

        await smsSender.SendAsync(
            phone,
            $"Your phone verification code is {code}. "
            + $"It expires in {_otpOptions.ExpiryMinutes} minutes.",
            cancellationToken);

        await auditService.LogAsync(
            user.Id,
            "Auth.Registered",
            nameof(ApplicationUser),
            user.Id,
            new { Role = role },
            cancellationToken: cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new RegisterResponse
        {
            UserId = user.Id,
            OtpSent = true,
            Message = "Registration successful. Verify your phone with the code sent."
        };
    }

    public async Task VerifyOtpAsync(
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var phone = RequestValidator.Phone(request.Phone, errors);
        RequestValidator.VerificationCode(request.Code, errors);
        RequestValidator.OtpPurpose(request.Purpose, errors);
        errors.ThrowIfAny();

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);

        if (user is null)
        {
            throw new BusinessException(
                "OTP_INVALID",
                "The verification code is incorrect.");
        }

        if (request.Purpose == OtpPurpose.VerifyEmail
            && string.IsNullOrWhiteSpace(user.Email))
        {
            throw new BusinessException(
                "OTP_INVALID",
                "The verification code is incorrect.");
        }

        await otpService.ValidateAsync(
            user, request.Purpose, request.Code, cancellationToken);

        switch (request.Purpose)
        {
            case OtpPurpose.VerifyPhone:
                user.PhoneNumberConfirmed = true;
                break;
            case OtpPurpose.VerifyEmail:
                user.EmailConfirmed = true;
                break;
            case OtpPurpose.ResetPassword:
                break;
            default:
                throw new BusinessException(
                    "OTP_INVALID",
                    "The verification code is incorrect.");
        }

        if (request.Purpose != OtpPurpose.ResetPassword)
        {
            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                throw IdentityFailure(updateResult, "USER_UPDATE_FAILED");
            }
        }

        await auditService.LogAsync(
            user.Id,
            "Auth.OtpVerified",
            nameof(ApplicationUser),
            user.Id,
            new { Purpose = request.Purpose.ToString() },
            cancellationToken: cancellationToken);
    }

    public async Task ResendOtpAsync(
        ResendOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var phone = RequestValidator.Phone(request.Phone, errors);
        RequestValidator.OtpPurpose(request.Purpose, errors);
        errors.ThrowIfAny();

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return;
        }

        var code = await otpService.CreateAsync(
            user, request.Purpose, cancellationToken);

        await smsSender.SendAsync(
            phone,
            $"Your {DescribePurpose(request.Purpose)} code is {code}. "
            + $"It expires in {_otpOptions.ExpiryMinutes} minutes.",
            cancellationToken);
    }

    public async Task<TokenResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();

        if (string.IsNullOrWhiteSpace(request.PhoneOrEmail))
        {
            errors.Add("phoneOrEmail", "Phone or email is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errors.Add("password", "Password is required.");
        }

        errors.ThrowIfAny();

        var user = await FindUserAsync(request.PhoneOrEmail, cancellationToken);

        if (user is null)
        {
            throw BusinessException.Unauthorized(
                "INVALID_CREDENTIALS",
                "Invalid phone/email or password.");
        }

        if (!user.IsActive)
        {
            throw BusinessException.Forbidden(
                "ACCOUNT_INACTIVE",
                "This account has been deactivated.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            throw new BusinessException(
                "ACCOUNT_LOCKED",
                "Too many failed attempts. The account is temporarily locked.",
                423);
        }

        if (!user.PhoneNumberConfirmed)
        {
            throw BusinessException.Forbidden(
                "ACCOUNT_NOT_VERIFIED",
                "Verify your phone number before logging in.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(
            user, request.Password);

        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);

            if (await userManager.IsLockedOutAsync(user))
            {
                throw new BusinessException(
                    "ACCOUNT_LOCKED",
                    "Too many failed attempts. The account is temporarily locked.",
                    423);
            }

            throw BusinessException.Unauthorized(
                "INVALID_CREDENTIALS",
                "Invalid phone/email or password.");
        }

        await userManager.ResetAccessFailedCountAsync(user);

        return await IssueTokensAsync(user, ipAddress, cancellationToken);
    }

    public async Task<TokenResponse> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw BusinessException.Unauthorized(
                "INVALID_REFRESH_TOKEN",
                "The refresh token is invalid.");
        }

        var hash = tokenService.HashRefreshToken(request.RefreshToken);

        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null)
        {
            throw BusinessException.Unauthorized(
                "INVALID_REFRESH_TOKEN",
                "The refresh token is invalid.");
        }

        if (stored.RevokedAt is not null)
        {
            await RevokeAllRefreshTokensAsync(
                stored.UserId, cancellationToken);

            throw BusinessException.Unauthorized(
                "REFRESH_TOKEN_REVOKED",
                "The refresh token has been revoked.");
        }

        if (stored.ExpiresAt <= clock.UtcNow)
        {
            throw BusinessException.Unauthorized(
                "REFRESH_TOKEN_EXPIRED",
                "The refresh token has expired.");
        }

        if (!stored.User.IsActive)
        {
            throw BusinessException.Forbidden(
                "ACCOUNT_INACTIVE",
                "This account has been deactivated.");
        }

        var (rawToken, entity) =
            tokenService.CreateRefreshToken(stored.UserId);

        stored.RevokedAt = clock.UtcNow;
        stored.ReplacedByTokenId = entity.Id;

        db.RefreshTokens.Add(entity);

        var roles = await userManager.GetRolesAsync(stored.User);
        var response = tokenService.CreateAccessToken(stored.User, roles);
        response.RefreshToken = rawToken;

        await db.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        var hash = tokenService.HashRefreshToken(request.RefreshToken);

        var stored = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.RevokedAt is not null)
        {
            return;
        }

        stored.RevokedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var phone = RequestValidator.Phone(request.Phone, errors);
        errors.ThrowIfAny();

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return;
        }

        try
        {
            var code = await otpService.CreateAsync(
                user, OtpPurpose.ResetPassword, cancellationToken);

            await smsSender.SendAsync(
                phone,
                $"Your password reset code is {code}. "
                + $"It expires in {_otpOptions.ExpiryMinutes} minutes.",
                cancellationToken);
        }
        catch (BusinessException)
        {
            // Never reveal whether an account exists or is in cooldown.
        }
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var phone = RequestValidator.Phone(request.Phone, errors);
        RequestValidator.VerificationCode(request.Code, errors);
        RequestValidator.Password(request.NewPassword, errors, "newPassword");
        errors.ThrowIfAny();

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new BusinessException(
                "OTP_INVALID",
                "The verification code is incorrect.");
        }

        await otpService.ValidateAsync(
            user, OtpPurpose.ResetPassword, request.Code, cancellationToken);

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);

        var resetResult = await userManager.ResetPasswordAsync(
            user, resetToken, request.NewPassword);

        if (!resetResult.Succeeded)
        {
            throw IdentityFailure(resetResult, "PASSWORD_INVALID");
        }

        await RevokeAllRefreshTokensAsync(user.Id, cancellationToken);

        await auditService.LogAsync(
            user.Id,
            "Auth.PasswordReset",
            nameof(ApplicationUser),
            user.Id,
            null,
            ipAddress,
            cancellationToken);
    }

    private async Task<TokenResponse> IssueTokensAsync(
        ApplicationUser user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (rawToken, entity) = tokenService.CreateRefreshToken(user.Id);

        db.RefreshTokens.Add(entity);

        var response = tokenService.CreateAccessToken(user, roles);
        response.RefreshToken = rawToken;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            user.Id,
            "Auth.LoggedIn",
            nameof(ApplicationUser),
            user.Id,
            null,
            ipAddress,
            cancellationToken);

        return response;
    }

    private async Task RevokeAllRefreshTokensAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in active)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApplicationUser?> FindUserAsync(
        string phoneOrEmail,
        CancellationToken cancellationToken)
    {
        var value = phoneOrEmail.Trim();

        if (value.Contains('@', StringComparison.Ordinal))
        {
            return await userManager.FindByEmailAsync(value);
        }

        if (PhoneNumber.TryNormalize(value, out var phone))
        {
            var byName = await userManager.FindByNameAsync(phone);

            if (byName is not null)
            {
                return byName;
            }

            return await db.Users.FirstOrDefaultAsync(
                u => u.PhoneNumber == phone, cancellationToken);
        }

        return await userManager.FindByEmailAsync(value);
    }

    private static string DescribePurpose(OtpPurpose purpose)
        => purpose switch
        {
            OtpPurpose.VerifyPhone => "phone verification",
            OtpPurpose.VerifyEmail => "email verification",
            OtpPurpose.ResetPassword => "password reset",
            _ => "verification"
        };

    private static BusinessException IdentityFailure(
        IdentityResult result,
        string code)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.Description).ToArray());

        return new BusinessException(
            code,
            string.Join(" ", result.Errors.Select(e => e.Description)),
            errors: errors);
    }
}
