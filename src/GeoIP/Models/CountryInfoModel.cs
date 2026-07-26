namespace GeoIP.Models;

public class CountryInfoModel
{
    public string? CountryIsoCode { get; set; }

    public string? Country { get; set; }

    public string? CountryImageBase64 { get; set; }

    public string? CountryImageBase64ForHtml => string.IsNullOrEmpty(CountryImageBase64)
        ? null
        : $"data:image/svg+xml;base64,{CountryImageBase64}";

    public string? CountryUrl { get; set; }
}
