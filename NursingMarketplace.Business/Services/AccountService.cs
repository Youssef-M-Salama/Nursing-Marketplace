using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AccountService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer lookupNormalizer,
    IOtpService otpService,
    ISmsSender smsSender,
    IAuditService auditService,
    IClock clock) : IAccountService
{
    public async Task<UserProfileResponse> GetMeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            throw BusinessException.NotFound(
                "USER_NOT_FOUND", "User was not found.");
        }

        return await ToProfileAsync(user);
    }

    public async Task<UserProfileResponse> UpdateMeAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            throw BusinessException.NotFound(
                "USER_NOT_FOUND", "User was not found.");
        }

        var errors = new ValidationCollector();
        var fullName = RequestValidator.FullName(request.FullName, errors);
        var language = RequestValidator.Language(
            request.PreferredLanguage, errors);
        var emailProvided = request.Email is not null;
        var newEmail = RequestValidator.OptionalEmail(request.Email, errors);
        errors.ThrowIfAny();

        var emailChanged = emailProvided
            && !string.Equals(
                user.Email, newEmail, StringComparison.OrdinalIgnoreCase);

        if (emailChanged && newEmail is not null)
        {
            var normalizedEmail = lookupNormalizer.NormalizeEmail(newEmail);

            var taken = await db.Users.AnyAsync(
                u => u.NormalizedEmail == normalizedEmail && u.Id != user.Id,
                cancellationToken);

            if (taken)
            {
                throw new BusinessException(
                    "USER_EXISTS",
                    "An account with this email address already exists.",
                    409,
                    new Dictionary<string, string[]>
                    {
                        ["email"] =
                        [
                            "An account with this email address already exists."
                        ]
                    });
            }
        }

        user.FullName = fullName;
        user.PreferredLanguage = language;

        if (emailChanged)
        {
            user.Email = newEmail;
            user.NormalizedEmail = newEmail is null
                ? null
                : lookupNormalizer.NormalizeEmail(newEmail);
            user.EmailConfirmed = false;
        }

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw IdentityFailure(result);
        }

        if (emailChanged && newEmail is not null)
        {
            var code = await otpService.CreateAsync(
                user, OtpPurpose.VerifyEmail, cancellationToken);

            await smsSender.SendAsync(
                user.PhoneNumber,
                $"Your email verification code is {code}.",
                cancellationToken);
        }

        await auditService.LogAsync(
            user.Id,
            "Account.Updated",
            nameof(ApplicationUser),
            user.Id,
            null,
            cancellationToken: cancellationToken);

        return await ToProfileAsync(user);
    }

    public async Task DeactivateAsync(
        Guid userId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            throw BusinessException.NotFound(
                "USER_NOT_FOUND", "User was not found.");
        }

        user.IsActive = false;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw IdentityFailure(result);
        }

        var now = clock.UtcNow;
        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            userId,
            "Account.Deactivated",
            nameof(ApplicationUser),
            userId,
            null,
            ipAddress,
            cancellationToken);
    }

    private async Task<UserProfileResponse> ToProfileAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);

        return new UserProfileResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? string.Empty,
            IsActive = user.IsActive,
            IsPhoneVerified = user.PhoneNumberConfirmed,
            IsEmailVerified = user.EmailConfirmed,
            PreferredLanguage = user.PreferredLanguage,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    private static BusinessException IdentityFailure(IdentityResult result)
        => new(
            "USER_UPDATE_FAILED",
            string.Join(" ", result.Errors.Select(e => e.Description)),
            errors: result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.Description).ToArray()));
}
