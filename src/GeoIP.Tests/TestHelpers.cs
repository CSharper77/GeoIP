using Microsoft.Extensions.Logging;
using Moq;

namespace GeoIP.Tests;

public static class TestHelpers
{
    private static GeoIPService? _sharedService;

    public static GeoIPService CreateInitializedService()
    {
        if (_sharedService != null) return _sharedService;

        var service = new GeoIPService();
        var logger = new Mock<ILogger<GeoIPService>>();
        service.Initialize(logger.Object);
        _sharedService = service;
        return _sharedService;
    }
}
