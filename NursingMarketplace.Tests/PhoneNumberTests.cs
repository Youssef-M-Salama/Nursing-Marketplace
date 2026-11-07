using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Tests;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("01000000001", "+201000000001")]
    [InlineData("+20 100 000 0001", "+201000000001")]
    [InlineData("00201000000001", "+201000000001")]
    [InlineData("  +201000000001  ", "+201000000001")]
    public void Normalize_ReturnsE164(string input, string expected)
    {
        Assert.Equal(expected, PhoneNumber.Normalize(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("+0000000000")]
    public void Normalize_RejectsInvalidValues(string input)
    {
        var exception = Assert.Throws<BusinessException>(
            () => PhoneNumber.Normalize(input));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Equal(400, exception.StatusCode);
    }

    [Fact]
    public void TryNormalize_ReturnsFalseForInvalidValue()
    {
        Assert.False(PhoneNumber.TryNormalize("nope", out var normalized));
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void Mask_HidesMiddleDigits()
    {
        Assert.Equal("+201******001", PhoneNumber.Mask("+201000000001"));
    }
}
