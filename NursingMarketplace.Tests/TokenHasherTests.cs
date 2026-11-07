using System.Text.RegularExpressions;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class TokenHasherTests
{
    [Fact]
    public void HmacSha256_IsDeterministic()
    {
        var first = TokenHasher.HmacSha256("123456", "secret");
        var second = TokenHasher.HmacSha256("123456", "secret");

        Assert.Equal(first, second);
        Assert.NotEqual(first, TokenHasher.HmacSha256("654321", "secret"));
    }

    [Fact]
    public void Sha256_IsDeterministicAndLowercaseHex()
    {
        var hash = TokenHasher.Sha256("refresh-token");

        Assert.Equal(hash, TokenHasher.Sha256("refresh-token"));
        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void GenerateOtp_ReturnsSixDigits()
    {
        for (var i = 0; i < 50; i++)
        {
            var code = TokenHasher.GenerateOtp();

            Assert.Matches(new Regex("^[0-9]{6}$"), code);
        }
    }

    [Fact]
    public void GenerateSecureToken_IsUrlSafeAndUnique()
    {
        var first = TokenHasher.GenerateSecureToken();
        var second = TokenHasher.GenerateSecureToken();

        Assert.NotEqual(first, second);
        Assert.DoesNotContain('+', first);
        Assert.DoesNotContain('/', first);
        Assert.DoesNotContain('=', first);
    }
}
