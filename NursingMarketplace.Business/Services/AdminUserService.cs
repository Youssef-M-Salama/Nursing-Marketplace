using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AdminUserService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer lookupNormalizer,
    IAuditService auditService) : IAdminUserService
{
    public async Task<UserProfileResponse> CreateAdminAsync(
        CreateAdminRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var fullName = RequestValidator.FullName(request.FullName, errors);
        var phone = RequestValidator.Phone(request.Phone, errors);
        var email = RequestValidator.RequiredEmail(request.Email, errors);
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

        var normalizedEmail = lookupNormalizer.NormalizeEmail(email);

        if (await db.Users.AnyAsync(
                u => u.NormalizedEmail == normalizedEmail,
                cancellationToken))
        {
            conflicts.Add(
                "email",
                "An account with this email address already exists.");
        }

        if (conflicts.HasErrors)
        {
            throw new BusinessException(
                "USER_EXISTS",
                "An account with these details already exists.",
                409,
                conflicts.ToDictionary());
        }

        var user = new ApplicationUser
        {
            UserName = phone,
            Email = email,
            EmailConfirmed = true,
            PhoneNumber = phone,
            PhoneNumberConfirmed = true,
            FullName = fullName,
            IsActive = true,
            PreferredLanguage = "ar"
        };

        var createResult = await userManager.CreateAsync(
            user, request.Password);

        if (!createResult.Succeeded)
        {
            throw IdentityFailure(createResult, "USER_CREATE_FAILED");
        }

        var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Admin);

        if (!roleResult.Succeeded)
        {
            throw IdentityFailure(roleResult, "USER_ROLE_FAILED");
        }

        await auditService.LogAsync(
            actorUserId,
            "Admin.Created",
            nameof(ApplicationUser),
            user.Id,
            new { Role = AppRoles.Admin },
            ipAddress,
            cancellationToken);

        var roles = await userManager.GetRolesAsync(user);

        return new UserProfileResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? AppRoles.Admin,
            IsActive = user.IsActive,
            IsPhoneVerified = user.PhoneNumberConfirmed,
            IsEmailVerified = user.EmailConfirmed,
            PreferredLanguage = user.PreferredLanguage,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    private static BusinessException IdentityFailure(
        IdentityResult result,
        string code)
        => new(
            code,
            string.Join(" ", result.Errors.Select(e => e.Description)),
            errors: result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.Description).ToArray()));
}
