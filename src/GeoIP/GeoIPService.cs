using GeoIP.Models;
using MaxMind.GeoIP2;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Reflection;
namespace GeoIP;

public class GeoIPService : IDisposable, IGeoIPService
{
    private readonly DatabaseReader _reader;
    private readonly MemoryStream _memoryStream;
    private readonly Dictionary<string, string> _flagsCache = new(StringComparer.OrdinalIgnoreCase);
    private const string DefaultUnknownCountryIsoCode = "nn"; // NN is often used to represent an unknown country
    private GeoIpInfoModel UnknownConfigurationModel { get; }

    public GeoIPService()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Note: The resource name follows the pattern: YourRootNamespace.FolderName.FileName.mmdb
        // You can check exact names using assembly.GetManifestResourceNames() if it fails.
        string resourceName = "GeoIP.Resources.GeoLite2-Country.mmdb";

        using (Stream? resourceStream = assembly.GetManifestResourceStream(resourceName))
        {
            if (resourceStream == null)
            {
                throw new FileNotFoundException($"Embedded database not found: {resourceName}");
            }

            // Copy to a MemoryStream so DatabaseReader can consume it.
            // DatabaseReader requires a seekable stream.
            _memoryStream = new MemoryStream();
            resourceStream.CopyTo(_memoryStream);
            _memoryStream.Position = 0; // Reset position to the beginning
        }

        // Initialize the MaxMind reader using the memory stream
        _reader = new DatabaseReader(_memoryStream);

        // cache flags
        var prefix = "GeoIP.wwwroot.flags.";
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                continue;

            using var stream = assembly.GetManifestResourceStream(name);
            if (stream == null) continue;

            using var ms = new MemoryStream();
            stream.CopyTo(ms);

            var isoCode = name[prefix.Length..^4];
            _flagsCache[isoCode] = $"{Convert.ToBase64String(ms.ToArray())}";
        }

        UnknownConfigurationModel =  new GeoIpInfoModel
        {
            IP = "Unknown",
            CountryInfo = new CountryInfoModel
            {
                Country = CountryTranslations.TryGetValue(DefaultUnknownCountryIsoCode.ToUpper(), out var translated) ? translated : throw new Exception("No translation for unknown country"),
                CountryImageBase64 = GetFlagBase64(DefaultUnknownCountryIsoCode),
                CountryUrl = $"_content/GeoIP/flags/{DefaultUnknownCountryIsoCode}.svg",
                CountryIsoCode = DefaultUnknownCountryIsoCode
            }
        };
    }


    public GeoIpInfoModel GetGeoIP(string? ip)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return UnknownConfigurationModel;
        }

        return GetModelUsingIP(ip);
    }

    public GeoIpInfoModel GetGeoIP(HttpContext context)
    {
        var ipString = GetClientIpAddress(context);
        if (string.IsNullOrWhiteSpace(ipString))
        {
            return UnknownConfigurationModel;
        }

        return GetModelUsingIP(ipString);
    }

    private GeoIpInfoModel GetModelUsingIP(string ipString)
    {
        var result = new GeoIpInfoModel();
        result.CountryInfo = new CountryInfoModel();
        result.IP = ipString;

        if (IPAddress.TryParse(ipString, out var ipAddress))
        {
            if(_reader.TryCountry(ipAddress, out var response))
            {
                result.CountryInfo.Country = !string.IsNullOrEmpty(response.Country.IsoCode)
                             && CountryTranslations.TryGetValue(response.Country.IsoCode, out var translated)
                ? translated
                : response.Country.Name ?? UnknownConfigurationModel.CountryInfo.Country;
                result.CountryInfo.CountryIsoCode = response.Country.IsoCode ?? UnknownConfigurationModel.CountryInfo.CountryIsoCode;

                if (!string.IsNullOrWhiteSpace(result.CountryInfo.CountryIsoCode))
                {
                    result.CountryInfo.CountryUrl = $"_content/GeoIP/flags/{result.CountryInfo.CountryIsoCode}.svg";
                    result.CountryInfo.CountryImageBase64 = GetFlagBase64(result.CountryInfo.CountryIsoCode);
                }
                
            }
            else
                return UnknownConfigurationModel;

        }
        else
            return UnknownConfigurationModel;

        return result;
    }

    public CountryInfoModel GetCountryInfoModel(string countryIsoCode)
    {
        var result = new CountryInfoModel
        {
            CountryIsoCode = countryIsoCode,
            Country = !string.IsNullOrEmpty(countryIsoCode)
                && CountryTranslations.TryGetValue(countryIsoCode, out var translated)
                ? translated
                : UnknownConfigurationModel.CountryInfo.Country,
            CountryUrl = $"_content/GeoIP/flags/{countryIsoCode}.svg",
            CountryImageBase64 = GetFlagBase64(countryIsoCode)
        };
        return result;
    }

    private string? GetFlagBase64(string isoCode)
    {
        return _flagsCache.TryGetValue(isoCode, out var base64) ? base64 : null;
    }


    private string? GetClientIpAddress(HttpContext context)
    {
        if (context == null)
            return null;

        string? ipAddress = null;

        // 1. Check Cloudflare specific header
        ipAddress = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault();

        // 2. Check standard Forwarded headers (RFC 7239)
        if (string.IsNullOrEmpty(ipAddress))
        {
            ipAddress = context.Request.Headers["Forwarded"].FirstOrDefault();
            if (!string.IsNullOrEmpty(ipAddress))
            {
                // Parse standard Forwarded header format (e.g.,for=192.0.2.60;proto=http;by=203.0.113.43)
                foreach (var part in ipAddress.Split(';'))
                {
                    if (part.Trim().StartsWith("for=", StringComparison.OrdinalIgnoreCase))
                    {
                        ipAddress = part.Split('=')[1].Trim('"').Trim();
                        // Handle bracketed IPv6 with ports if necessary
                        if (ipAddress.StartsWith("[") && ipAddress.EndsWith("]"))
                        {
                            ipAddress = ipAddress.Trim('[', ']');
                        }
                        break;
                    }
                }
            }
        }

        // 3. Check X-Forwarded-For header (Most common for standard reverse proxies like Nginx, AWS ELB, Azure)
        if (string.IsNullOrEmpty(ipAddress) || !IPAddress.TryParse(ipAddress, out _))
        {
            var xForwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(xForwardedFor))
            {
                // The X-Forwarded-For header can contain a comma-separated list of IPs (Client, Proxy1, Proxy2...)
                // The first IP is always the original client's real public IP.
                var ips = xForwardedFor.Split(',');
                if (ips.Length > 0)
                {
                    ipAddress = ips[0].Trim();
                }
            }
        }

        // 4. Check other common proxy headers
        if (string.IsNullOrEmpty(ipAddress) || !IPAddress.TryParse(ipAddress, out _))
        {
            ipAddress = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        }

        // 5. Fallback to direct connection RemoteIpAddress if no proxy headers are found
        if (string.IsNullOrEmpty(ipAddress) || !IPAddress.TryParse(ipAddress, out _))
        {
            var remoteIp = context.Connection.RemoteIpAddress;
            if (remoteIp != null)
            {
                // Map IPv4-mapped IPv6 addresses back to standard IPv4 if needed
                if (remoteIp.IsIPv4MappedToIPv6)
                {
                    remoteIp = remoteIp.MapToIPv4();
                }
                ipAddress = remoteIp.ToString();
            }
        }

        // Cleanup potential port numbers appended to the IP string (e.g., "123.45.67.89:54321")
        if (!string.IsNullOrEmpty(ipAddress) && ipAddress.Contains(':') && IPAddress.TryParse(ipAddress, out var parsedIp))
        {
            ipAddress = parsedIp.ToString();
        }
        else if (!string.IsNullOrEmpty(ipAddress) && ipAddress.Contains(':'))
        {
            // Fallback split if standard parse fails due to trailing port notation on raw strings
            var lastColonIndex = ipAddress.LastIndexOf(':');
            // Ensure it's not an IPv6 address colon string mismatch
            if (lastColonIndex > 0 && !ipAddress.Contains(']'))
            {
                ipAddress = ipAddress.Substring(0, lastColonIndex);
            }
        }

        return string.IsNullOrEmpty(ipAddress) ? null : ipAddress;
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _memoryStream?.Dispose();
    }
}
