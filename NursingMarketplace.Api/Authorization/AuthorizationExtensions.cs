using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Api.Authorization;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddApiAuthorization(
        this IServiceCollection services)
    {
        services.AddScoped<
            Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
            ApprovedNurseHandler>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                AppPolicies.RequireAdmin,
                policy => policy.RequireRole(AppRoles.Admin));

            options.AddPolicy(
                AppPolicies.ApprovedNurse,
                policy => policy
                    .RequireRole(AppRoles.Nurse)
                    .AddRequirements(new ApprovedNurseRequirement()));
        });

        return services;
    }
}
