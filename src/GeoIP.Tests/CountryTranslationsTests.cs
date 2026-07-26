using System.Globalization;

namespace GeoIP.Tests;

public class CountryTranslationsTests
{
    [Fact]
    public void TryGetValue_WithValidIsoCode_ReturnsTrue()
    {
        var result = CountryTranslations.TryGetValue("US", out var name);

        Assert.True(result);
        Assert.NotNull(name);
        Assert.NotEmpty(name);
    }

    [Theory]
    [InlineData("US")]
    [InlineData("SA")]
    [InlineData("FR")]
    [InlineData("EG")]
    [InlineData("JP")]
    [InlineData("BR")]
    public void TryGetValue_WithKnownIsoCode_ReturnsTranslation(string isoCode)
    {
        var result = CountryTranslations.TryGetValue(isoCode, out var name);

        Assert.True(result);
        Assert.NotNull(name);
        Assert.NotEmpty(name);
    }

    [Theory]
    [InlineData("XX")]
    [InlineData("ZZ")]
    [InlineData("INVALID")]
    public void TryGetValue_WithUnknownIsoCode_ReturnsFalse(string isoCode)
    {
        var result = CountryTranslations.TryGetValue(isoCode, out var name);

        Assert.False(result);
        Assert.Null(name);
    }

    [Fact]
    public void TryGetValue_IsCaseInsensitive()
    {
        var upper = CountryTranslations.TryGetValue("US", out var upperName);
        var lower = CountryTranslations.TryGetValue("us", out var lowerName);
        var mixed = CountryTranslations.TryGetValue("Us", out var mixedName);

        Assert.True(upper);
        Assert.True(lower);
        Assert.True(mixed);
        Assert.Equal(upperName, lowerName);
        Assert.Equal(upperName, mixedName);
    }

    [Fact]
    public void TryGetValue_WithEnglishCulture_ReturnsEnglishName()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var result = CountryTranslations.TryGetValue("US", out var name);

            Assert.True(result);
            Assert.NotNull(name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void TryGetValue_WithArabicCulture_ReturnsArabicName()
    {
        var culture = CultureInfo.GetCultureInfo("ar");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var result = CountryTranslations.TryGetValue("SA", out var name);

            Assert.True(result);
            Assert.NotNull(name);
            Assert.Contains("\u0627\u0644\u0645\u0645\u0644\u0643\u0629", name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void TryGetValue_WithSpanishCulture_ReturnsSpanishName()
    {
        var culture = CultureInfo.GetCultureInfo("es");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var result = CountryTranslations.TryGetValue("US", out var name);

            Assert.True(result);
            Assert.NotNull(name);
            Assert.Equal("Estados Unidos", name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void TryGetValue_WithFrenchCulture_ReturnsFrenchName()
    {
        var culture = CultureInfo.GetCultureInfo("fr");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var result = CountryTranslations.TryGetValue("FR", out var name);

            Assert.True(result);
            Assert.NotNull(name);
            Assert.Equal("France", name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
