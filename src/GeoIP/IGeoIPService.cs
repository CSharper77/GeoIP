using GeoIP.Models;
using Microsoft.AspNetCore.Http;

namespace GeoIP;

public interface IGeoIPService : IDisposable
{
    CountryInfoModel GetCountryInfoModel(string countryIsoCode);
    GeoIpInfoModel GetGeoIP(HttpContext context);
    GeoIpInfoModel GetGeoIP(string? ip);
}