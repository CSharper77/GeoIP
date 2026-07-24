using System;
using System.Collections.Generic;
using System.Text;

namespace GeoIP.Models;

public record GeoIpInfoModel
{
    public string? IP { get; set; }

    public CountryInfoModel CountryInfo { get; set; } = new();

}

