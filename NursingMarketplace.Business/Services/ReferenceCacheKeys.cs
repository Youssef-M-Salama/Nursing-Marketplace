using Microsoft.Extensions.Caching.Memory;

namespace NursingMarketplace.Business.Services;

internal static class ReferenceCacheKeys
{
    public const string Governorates = "reference:governorates";

    public const string Cities = "reference:cities";

    public const string Specialties = "reference:specialties";

    public const string Services = "reference:services";

    private static readonly string[] All =
    [
        Governorates,
        Cities,
        Specialties,
        Services
    ];

    public static void Invalidate(IMemoryCache cache)
    {
        foreach (var key in All)
        {
            cache.Remove(key);
        }
    }
}
