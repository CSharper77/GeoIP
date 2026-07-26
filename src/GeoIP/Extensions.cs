using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GeoIP;

public static class Extensions
{
    public static IServiceCollection AddGeoIP(this IServiceCollection services)
    {
        services.AddSingleton<IGeoIPService>(sp =>
        {
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger<GeoIPService>();
            var service = new GeoIPService();
            service.Initialize(logger);
            return service;
        });
        return services;
    }
}
