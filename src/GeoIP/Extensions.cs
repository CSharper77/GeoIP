using Microsoft.Extensions.DependencyInjection;

namespace GeoIP;

public static class Extensions
{
    public static IServiceCollection AddGeoIP(this IServiceCollection services)
    {
        services.AddSingleton<IGeoIPService, GeoIPService>();
        return services;
    }
}
