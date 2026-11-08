using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AdminUserService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer lookupNormalizer,
    IAuditService auditService,
    IClock clock) : IAdminUserService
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

    public async Task<PagedResponse<AdminUserListItemResponse>> GetUsersAsync(
        AdminUserQuery query,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var role = RequestValidator.OptionalRoleFilter(query.Role, errors);
        errors.ThrowIfAny();

        var (page, pageSize) = Pagination.Normalize(query.Page, query.PageSize);

        var usersQuery = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();

            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(term)
                || (u.PhoneNumber != null
                    && u.PhoneNumber.ToLower().Contains(term))
                || (u.Email != null
                    && u.Email.ToLower().Contains(term)));
        }

        if (query.IsActive is not null)
        {
            usersQuery = usersQuery.Where(u => u.IsActive == query.IsActive);
        }

        if (role is not null)
        {
            var roleId = await db.Roles
                .Where(r => r.Name == role)
                .Select(r => r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (roleId == Guid.Empty)
            {
                return new PagedResponse<AdminUserListItemResponse>
                {
                    Items = [],
                    Page = page,
                    PageSize = pageSize,
                    Total = 0
                };
            }

            usersQuery = usersQuery.Where(u => db.UserRoles.Any(
                ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var total = await usersQuery.CountAsync(cancellationToken);

        var users = await usersQuery
            .OrderByDescending(u => u.CreatedAt)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var roles = await GetRolesAsync(
            users.Select(u => u.Id).ToList(),
            cancellationToken);

        var items = users
            .Select(u => ToListItem(
                u,
                roles.GetValueOrDefault(u.Id) ?? string.Empty))
            .ToList();

        return new PagedResponse<AdminUserListItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            Total = total
        };
    }

    public async Task<UserProfileResponse> GetUserAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw BusinessException.NotFound(
                "USER_NOT_FOUND",
                "User was not found.");

        var roles = await GetRolesAsync([user.Id], cancellationToken);

        return ToProfile(
            user,
            roles.GetValueOrDefault(user.Id) ?? string.Empty);
    }

    public async Task<UserProfileResponse> SetUserActiveAsync(
        Guid id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (id == actorUserId && !isActive)
        {
            throw BusinessException.Forbidden(
                "CANNOT_DEACTIVATE_SELF",
                "Administrators cannot deactivate their own account.");
        }

        var user = await userManager.FindByIdAsync(id.ToString())
            ?? throw BusinessException.NotFound(
                "USER_NOT_FOUND",
                "User was not found.");

        user.IsActive = isActive;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw IdentityFailure(result, "USER_UPDATE_FAILED");
        }

        if (!isActive)
        {
            var now = clock.UtcNow;

            var activeTokens = await db.RefreshTokens
                .Where(t => t.UserId == id && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        await auditService.LogAsync(
            actorUserId,
            isActive ? "Admin.UserActivated" : "Admin.UserDeactivated",
            nameof(ApplicationUser),
            user.Id,
            new { user.IsActive },
            ipAddress,
            cancellationToken);

        var roles = await userManager.GetRolesAsync(user);

        return ToProfile(
            user,
            roles.FirstOrDefault() ?? string.Empty);
    }

    private async Task<Dictionary<Guid, string>> GetRolesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var rows = await db.UserRoles
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(
                db.Roles,
                ur => ur.RoleId,
                role => role.Id,
                (ur, role) => new { ur.UserId, role.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => group.First().Name ?? string.Empty);
    }

    private static AdminUserListItemResponse ToListItem(
        ApplicationUser user,
        string role)
        => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Email = user.Email,
            Role = role,
            IsActive = user.IsActive,
            IsPhoneVerified = user.PhoneNumberConfirmed,
            IsEmailVerified = user.EmailConfirmed,
            PreferredLanguage = user.PreferredLanguage,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

    private static UserProfileResponse ToProfile(
        ApplicationUser user,
        string role)
        => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Role = role,
            IsActive = user.IsActive,
            IsPhoneVerified = user.PhoneNumberConfirmed,
            IsEmailVerified = user.EmailConfirmed,
            PreferredLanguage = user.PreferredLanguage,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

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
