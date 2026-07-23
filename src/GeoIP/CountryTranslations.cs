using System.Collections.Concurrent;
using System.Resources;

namespace GeoIP;

internal static class CountryTranslations
{
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _allTranslations = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    private static void EnsureLoaded()
    {
        if (_loaded) return;

        var assembly = typeof(GeoIPService).Assembly;
        var rm = new ResourceManager("GeoIP.Resources.GeoIP", assembly);
        var cultures = new[] { "", "ar", "es", "fr" };

        foreach (var cultureName in cultures)
        {
            var culture = string.IsNullOrEmpty(cultureName)
                ? System.Globalization.CultureInfo.InvariantCulture
                : new System.Globalization.CultureInfo(cultureName);

            var set = rm.GetResourceSet(culture, true, false);
            if (set == null) continue;

            foreach (System.Collections.DictionaryEntry entry in set)
            {
                if (entry.Key is string isoCode && entry.Value is string translation)
                {
                    var cultureMap = _allTranslations.GetOrAdd(isoCode, _ => new(StringComparer.OrdinalIgnoreCase));
                    cultureMap[cultureName] = translation;
                }
            }
        }

        _loaded = true;
    }

    public static bool TryGetValue(string isoCode, out string? name)
    {
        EnsureLoaded();

        if (!_allTranslations.TryGetValue(isoCode, out var cultureMap))
        {
            name = null;
            return false;
        }

        var culture = System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
        if (cultureMap.TryGetValue(culture, out name))
            return true;

        if (cultureMap.TryGetValue("", out name))
            return true;

        name = null;
        return false;
    }
}
