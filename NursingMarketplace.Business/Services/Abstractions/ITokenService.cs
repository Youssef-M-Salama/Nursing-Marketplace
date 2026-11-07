using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface ITokenService
{
    TokenResponse CreateAccessToken(
        ApplicationUser user,
        IEnumerable<string> roles);

    (string RawToken, RefreshToken Entity) CreateRefreshToken(Guid userId);

    string HashRefreshToken(string token);
}
