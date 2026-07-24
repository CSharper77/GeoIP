using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeoIP;

public static class Extensions
{
    public static void AddGeoIP(this IServiceCollection services)
    {
        //services.AddHttpContextAccessor();
        services.AddSingleton<IGeoIPService, GeoIPService>();
    }
}
