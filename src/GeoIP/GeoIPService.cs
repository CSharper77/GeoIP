using System.Collections.Frozen;
using System.Net;
using System.Reflection;
using GeoIP.Models;
using MaxMind.GeoIP2;
using Microsoft.AspNetCore.Http;

namespace GeoIP;

public class GeoIPService : IDisposable, IGeoIPService
{
    private readonly DatabaseReader _reader;
    private readonly MemoryStream _memoryStream;
    private readonly FrozenDictionary<string, string> _flagsCache;
    private const string DefaultUnknownCountryIsoCode = "nn";
    private GeoIpInfoModel UnknownConfigurationModel { get; }

    public GeoIPService()
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourceName = "GeoIP.Resources.GeoLite2-Country.mmdb";

        using (var resourceStream = assembly.GetManifestResourceStream(resourceName))
        {
            if (resourceStream == null)
            {
                throw new FileNotFoundException($"Embedded database not found: {resourceName}");
            }

            _memoryStream = new MemoryStream();
            resourceStream.CopyTo(_memoryStream);
            _memoryStream.Position = 0;
        }

        _reader = new DatabaseReader(_memoryStream);

        var flagsDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        const string prefix = "GeoIP.wwwroot.flags.";
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                continue;

            using var stream = assembly.GetManifestResourceStream(name);
            if (stream == null) continue;

            using var ms = new MemoryStream();
            stream.CopyTo(ms);

            var isoCode = name[prefix.Length..^4];
            flagsDict[isoCode] = Convert.ToBase64String(ms.ToArray());
        }
        _flagsCache = flagsDict.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

        var unknownCountryName = CountryTranslations.TryGetValue(DefaultUnknownCountryIsoCode, out var translated)
            ? translated
            : "Unknown";

        UnknownConfigurationModel = new GeoIpInfoModel
        {
            IP = "Unknown",
            CountryInfo = new CountryInfoModel
            {
                Country = unknownCountryName,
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
        if (!IPAddress.TryParse(ipString, out var ipAddress) || !_reader.TryCountry(ipAddress, out var response))
        {
            return UnknownConfigurationModel;
        }

        var isoCode = response.Country.IsoCode;
        string countryIso = !string.IsNullOrWhiteSpace(isoCode)
            ? isoCode
            : (UnknownConfigurationModel.CountryInfo.CountryIsoCode ?? DefaultUnknownCountryIsoCode);

        string countryName;
        if (!string.IsNullOrEmpty(isoCode) && CountryTranslations.TryGetValue(isoCode, out var translated))
        {
            countryName = translated!;
        }
        else
        {
            countryName = response.Country.Name ?? UnknownConfigurationModel.CountryInfo.Country ?? "Unknown";
        }

        return new GeoIpInfoModel
        {
            IP = ipString,
            CountryInfo = new CountryInfoModel
            {
                CountryIsoCode = countryIso,
                Country = countryName,
                CountryUrl = $"_content/GeoIP/flags/{countryIso}.svg",
                CountryImageBase64 = GetFlagBase64(countryIso)
            }
        };
    }

    public CountryInfoModel GetCountryInfoModel(string countryIsoCode)
    {
        var isoCode = string.IsNullOrWhiteSpace(countryIsoCode) ? DefaultUnknownCountryIsoCode : countryIsoCode;
        var countryName = CountryTranslations.TryGetValue(isoCode, out var translated)
            ? translated!
            : UnknownConfigurationModel.CountryInfo.Country;

        return new CountryInfoModel
        {
            CountryIsoCode = isoCode,
            Country = countryName,
            CountryUrl = $"_content/GeoIP/flags/{isoCode}.svg",
            CountryImageBase64 = GetFlagBase64(isoCode)
        };
    }

    private string? GetFlagBase64(string? isoCode)
    {
        if (string.IsNullOrEmpty(isoCode)) return null;
        return _flagsCache.TryGetValue(isoCode, out var base64) ? base64 : null;
    }

    private static string? GetClientIpAddress(HttpContext context)
    {
        if (context == null)
            return null;

        var headers = context.Request.Headers;

        // 1. Check Cloudflare header
        if (headers.TryGetValue("CF-Connecting-IP", out var cfIp) && !string.IsNullOrWhiteSpace(cfIp))
        {
            var rawIp = GetFirstIpAddress(cfIp.ToString());
            if (IsValidIp(rawIp)) return rawIp;
        }

        // 2. Check standard Forwarded header (RFC 7239)
        if (headers.TryGetValue("Forwarded", out var forwarded) && !string.IsNullOrWhiteSpace(forwarded))
        {
            var rawIp = ParseForwardedHeader(forwarded.ToString());
            if (IsValidIp(rawIp)) return rawIp;
        }

        // 3. Check X-Forwarded-For header
        if (headers.TryGetValue("X-Forwarded-For", out var xForwardedFor) && !string.IsNullOrWhiteSpace(xForwardedFor))
        {
            var rawIp = GetFirstIpAddress(xForwardedFor.ToString());
            if (IsValidIp(rawIp)) return rawIp;
        }

        // 4. Check X-Real-IP
        if (headers.TryGetValue("X-Real-IP", out var xRealIp) && !string.IsNullOrWhiteSpace(xRealIp))
        {
            var rawIp = CleanIpString(xRealIp.ToString());
            if (IsValidIp(rawIp)) return rawIp;
        }

        // 5. Fallback to RemoteIpAddress
        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp != null)
        {
            if (remoteIp.IsIPv4MappedToIPv6)
            {
                remoteIp = remoteIp.MapToIPv4();
            }
            return remoteIp.ToString();
        }

        return null;
    }

    private static string? GetFirstIpAddress(string headerValue)
    {
        var span = headerValue.AsSpan().Trim();
        var commaIndex = span.IndexOf(',');
        if (commaIndex >= 0)
        {
            span = span[..commaIndex].Trim();
        }
        return CleanIpSpan(span);
    }

    private static string? ParseForwardedHeader(string headerValue)
    {
        var span = headerValue.AsSpan();
        while (!span.IsEmpty)
        {
            var semicolonIndex = span.IndexOf(';');
            var segment = semicolonIndex >= 0 ? span[..semicolonIndex] : span;
            segment = segment.Trim();

            if (segment.StartsWith("for=", StringComparison.OrdinalIgnoreCase))
            {
                var ipSpan = segment[4..].Trim().Trim('"');
                if (ipSpan.StartsWith("[", StringComparison.Ordinal) && ipSpan.EndsWith("]", StringComparison.Ordinal))
                {
                    ipSpan = ipSpan[1..^1];
                }
                return CleanIpSpan(ipSpan);
            }

            if (semicolonIndex < 0) break;
            span = span[(semicolonIndex + 1)..];
        }
        return null;
    }

    private static string? CleanIpString(string rawIp)
    {
        return CleanIpSpan(rawIp.AsSpan().Trim());
    }

    private static string? CleanIpSpan(ReadOnlySpan<char> span)
    {
        if (span.IsEmpty) return null;

        var ipStr = span.ToString();
        if (IPAddress.TryParse(ipStr, out var parsed))
        {
            return parsed.ToString();
        }

        var lastColon = span.LastIndexOf(':');
        if (lastColon > 0)
        {
            var hostPort = span[..lastColon].Trim().Trim('[').Trim(']');
            var hostStr = hostPort.ToString();
            if (IPAddress.TryParse(hostStr, out parsed))
            {
                return parsed.ToString();
            }
        }

        return null;
    }

    private static bool IsValidIp(string? ip) => !string.IsNullOrEmpty(ip) && IPAddress.TryParse(ip, out _);

    public void Dispose()
    {
        _reader?.Dispose();
        _memoryStream?.Dispose();
        GC.SuppressFinalize(this);
    }
}
