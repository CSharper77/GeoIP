using System;
using System.Collections.Generic;
using System.Text;

namespace GeoIP;

public record GeoIPModel
{
    public string? IP { get; set; }

    public string? CountryIsoCode { get; set; }

    public string? Country { get; set; }

    public string? CountryImageBase64 { get; set; }

    public string? CountryImageBase64ForHtml => $"data:image/svg+xml;base64, {CountryImageBase64}";

    public string? CountryUrl { get; set; }

}

