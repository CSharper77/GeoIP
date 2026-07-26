![Tests](https://github.com/CSharper77/GeoIP/actions/workflows/publish-nuget.yml/badge.svg)

# GeoIP

A lightweight Blazor library for retrieving geolocation information from IP addresses. Built on top of [MaxMind GeoLite2](https://www.maxmind.com/en/geolite2/signup) with built-in country flag images and multi-language support.

## Features

- Resolve country information from any IP address
- Embedded GeoLite2 country database (no external files needed)
- Built-in country flag SVGs (249 countries)
- Multi-language country names (English, Arabic, French, Spanish)
- Blazor `IPCountry` component for easy rendering
- Header-aware IP resolution (Cloudflare, X-Forwarded-For, Forwarded, X-Real-IP)
- Thread-safe with `FrozenDictionary` lookups
- Logs initialization time for each resource

## Installation

```bash
dotnet add package GeoIP
```

## Setup

Register the service in `Program.cs`:

```csharp
using GeoIP;

var builder = WebApplication.CreateBuilder(args);

// Add GeoIP service
builder.Services.AddGeoIP();
```

> `AddGeoIP()` requires `ILoggerFactory` to be registered. It is included by default in ASP.NET Core projects via `WebApplication.CreateBuilder`.

## Usage

### Inject the Service

```csharp
@inject IGeoIPService GeoIPService
```

### Get Country by IP Address

```csharp
var result = GeoIPService.GetGeoIP("8.8.8.8");

Console.WriteLine(result.IP);                        // "8.8.8.8"
Console.WriteLine(result.CountryInfo.Country);       // "United States"
Console.WriteLine(result.CountryInfo.CountryIsoCode); // "US"
Console.WriteLine(result.CountryInfo.CountryUrl);    // "_content/GeoIP/flags/us.svg"
```

### Get Country from HttpContext

Automatically resolves the client IP from request headers (Cloudflare, X-Forwarded-For, Forwarded, X-Real-IP, or direct connection):

```csharp
var result = GeoIPService.GetGeoIP(HttpContext);
```

### Get Country by ISO Code

```csharp
var country = GeoIPService.GetCountryInfoModel("SA");

Console.WriteLine(country.Country);       // "Saudi Arabia" (or translated based on culture)
Console.WriteLine(country.CountryIsoCode); // "SA"
Console.WriteLine(country.CountryUrl);    // "_content/GeoIP/flags/sa.svg"
```

### Blazor Component

Render a country flag image directly with the `<IPCountry>` component:

```razor
@using GeoIP

<!-- By IP address -->
<IPCountry IP="8.8.8.8" />

<!-- By country ISO code -->
<IPCountry CountryIsoCode="SA" />

<!-- From current request context -->
<IPCountry HttpContext=" HttpContext" />

<!-- With custom size and attributes -->
<IPCountry IP="8.8.8.8" Width="32" Height="24" class="flag" />
```

#### IPCountry Parameters

| Parameter       | Type           | Description                                                  |
|-----------------|----------------|--------------------------------------------------------------|
| `IP`            | `string?`      | IP address to look up                                        |
| `HttpContext`   | `HttpContext?` | HTTP context to extract client IP from                       |
| `CountryIsoCode`| `string?`      | Direct ISO country code (overrides IP and HttpContext)       |
| `Width`         | `int`          | Image width in pixels (default: `20`)                        |
| `Height`        | `int?`         | Image height in pixels                                       |
| Attributes      |                | Any additional HTML attributes (e.g., `class`, `style`)     |

## Multi-Language Support

Country names are automatically translated based on the current culture. The library supports:

| Culture | Language |
|---------|----------|
| `en`    | English (default/fallback) |
| `ar`    | Arabic   |
| `fr`    | French   |
| `es`    | Spanish  |

Set the culture in `Program.cs`:

```csharp
using System.Globalization;
using Microsoft.AspNetCore.Localization;

var supportedCultures = new[]
{
    new CultureInfo("en-US"),
    new CultureInfo("fr-FR"),
    new CultureInfo("es-ES"),
    new CultureInfo("ar")
};

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

app.UseRequestLocalization(localizationOptions);
```

## Models

### `GeoIpInfoModel`

| Property     | Type               | Description                        |
|--------------|--------------------|------------------------------------|
| `IP`         | `string?`          | The queried IP address             |
| `CountryInfo`| `CountryInfoModel` | Country information                |

### `CountryInfoModel`

| Property                | Type       | Description                                  |
|-------------------------|------------|----------------------------------------------|
| `CountryIsoCode`        | `string?`  | Two-letter ISO country code                  |
| `Country`               | `string?`  | Country name in the current culture          |
| `CountryUrl`            | `string?`  | Path to the SVG flag image                   |
| `CountryImageBase64`    | `string?`  | Base64-encoded SVG flag image                |
| `CountryImageBase64ForHtml` | `string?` | Data URI for use in `<img>` tags         |

## License

See [LICENSE](LICENSE) for details.
