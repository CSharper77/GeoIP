#pragma warning disable CS8604, CS8625

using System.Globalization;
using Microsoft.AspNetCore.Http;
using Moq;

namespace GeoIP.Tests;

public class GeoIPServiceTests
{
    private readonly GeoIPService _service = TestHelpers.CreateInitializedService();

    [Fact]
    public void GetGeoIP_WithNull_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP((string?)null);

        Assert.NotNull(result);
        Assert.Equal("Unknown", result.IP);
        Assert.Equal("nn", result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithEmptyString_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP("");

        Assert.NotNull(result);
        Assert.Equal("Unknown", result.IP);
        Assert.Equal("nn", result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithWhitespace_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP("   ");

        Assert.NotNull(result);
        Assert.Equal("Unknown", result.IP);
        Assert.Equal("nn", result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithInvalidIp_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP("not-an-ip");

        Assert.NotNull(result);
        Assert.Equal("Unknown", result.IP);
        Assert.Equal("nn", result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithValidGoogleIp_ReturnsCountryInfo()
    {
        var result = _service.GetGeoIP("8.8.8.8");

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
        Assert.NotEmpty(result.CountryInfo.CountryIsoCode);
        Assert.NotNull(result.CountryInfo.Country);
        Assert.NotEmpty(result.CountryInfo.Country);
        Assert.StartsWith("_content/GeoIP/flags/", result.CountryInfo.CountryUrl);
    }

    [Fact]
    public void GetGeoIP_WithValidLocalhost_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP("127.0.0.1");

        Assert.NotNull(result);
        Assert.Equal("nn", result.CountryInfo.CountryIsoCode);
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("1.1.1.1")]
    public void GetGeoIP_WithPublicIp_ReturnsNonNullFlag(string ip)
    {
        var result = _service.GetGeoIP(ip);

        Assert.NotNull(result);
        Assert.NotNull(result.CountryInfo.CountryImageBase64);
    }

    [Fact]
    public void GetCountryInfoModel_WithValidIsoCode_ReturnsCountryInfo()
    {
        var result = _service.GetCountryInfoModel("US");

        Assert.NotNull(result);
        Assert.Equal("US", result.CountryIsoCode);
        Assert.NotNull(result.Country);
        Assert.NotEmpty(result.Country);
        Assert.Equal("_content/GeoIP/flags/US.svg", result.CountryUrl);
        Assert.NotNull(result.CountryImageBase64);
    }

    [Fact]
    public void GetCountryInfoModel_WithEmptyIsoCode_ReturnsUnknownCountry()
    {
        var result = _service.GetCountryInfoModel("");

        Assert.NotNull(result);
        Assert.Equal("nn", result.CountryIsoCode);
    }

    [Fact]
    public void GetCountryInfoModel_WithNullIsoCode_ReturnsUnknownCountry()
    {
        var result = _service.GetCountryInfoModel(null as string);

        Assert.NotNull(result);
        Assert.Equal("nn", result.CountryIsoCode);
    }

    [Fact]
    public void GetCountryInfoModel_WithUnknownIsoCode_ReturnsUnknownCountry()
    {
        var result = _service.GetCountryInfoModel("ZZ");

        Assert.NotNull(result);
        Assert.Equal("ZZ", result.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_NullContext_ReturnsUnknownModel()
    {
        var result = _service.GetGeoIP((HttpContext?)null);

        Assert.NotNull(result);
        Assert.Equal("Unknown", result.IP);
    }

    [Fact]
    public void GetGeoIP_WithContext_CloudflareHeader_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["CF-Connecting-IP"] = "8.8.8.8";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_XForwardedFor_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "8.8.8.8";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_XForwardedFor_MultipleIps_ReturnsFirst()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "8.8.8.8, 74.125.224.72";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
    }

    [Fact]
    public void GetGeoIP_WithContext_ForwardedHeader_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["Forwarded"] = "for=8.8.8.8;proto=http";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_ForwardedHeader_WithQuotedIp_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["Forwarded"] = "for=\"8.8.8.8\";proto=http";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
    }

    [Fact]
    public void GetGeoIP_WithContext_XRealIp_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Real-IP"] = "8.8.8.8";

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_RemoteIpAddress_ReturnsCountryInfo()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("8.8.8.8");

        var result = _service.GetGeoIP(context);

        Assert.NotNull(result);
        Assert.Equal("8.8.8.8", result.IP);
        Assert.NotNull(result.CountryInfo.CountryIsoCode);
    }

    [Fact]
    public void GetGeoIP_WithContext_CloudflareTakesPriority()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["CF-Connecting-IP"] = "1.1.1.1";
        context.Request.Headers["X-Forwarded-For"] = "8.8.8.8";

        var result = _service.GetGeoIP(context);

        Assert.Equal("1.1.1.1", result.IP);
    }

    [Fact]
    public void Initialize_CalledTwice_DoesNotThrow()
    {
        var service = new GeoIPService();
        var logger = new Mock<Microsoft.Extensions.Logging.ILogger<GeoIPService>>();

        service.Initialize(logger.Object);
        service.Initialize(logger.Object);

        var result = service.GetGeoIP("8.8.8.8");
        Assert.NotNull(result);
    }

    [Fact]
    public void GetCountryInfoModel_WithArabicCulture_ReturnsArabicName()
    {
        var culture = CultureInfo.GetCultureInfo("ar");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var result = _service.GetCountryInfoModel("SA");

            Assert.NotNull(result);
            Assert.Contains("\u0627\u0644\u0645\u0645\u0644\u0643\u0629", result.Country);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void CountryInfoModel_FlagUrl_IsValidFormat()
    {
        var result = _service.GetCountryInfoModel("US");

        Assert.Equal("_content/GeoIP/flags/US.svg", result.CountryUrl);
    }

    [Fact]
    public void CountryInfoModel_FlagBase64_IsNotEmpty()
    {
        var result = _service.GetCountryInfoModel("US");

        Assert.NotNull(result.CountryImageBase64);
        Assert.NotEmpty(result.CountryImageBase64);
    }

    [Fact]
    public void CountryInfoModel_FlagBase64ForHtml_ContainsDataUri()
    {
        var result = _service.GetCountryInfoModel("US");

        Assert.NotNull(result.CountryImageBase64ForHtml);
        Assert.StartsWith("data:image/svg+xml;base64,", result.CountryImageBase64ForHtml);
    }
}
