using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Api.Authorization;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddApiAuthorization(
        this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                AppPolicies.RequireAdmin,
                policy => policy.RequireRole(AppRoles.Admin));
        });

        return services;
    }
}
