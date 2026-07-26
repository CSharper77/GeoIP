using System.Collections.Frozen;
using System.Globalization;
using System.Resources;

namespace GeoIP;

internal static class CountryTranslations
{
    private static readonly FrozenDictionary<string, FrozenDictionary<string, string>> _allTranslations;

    static CountryTranslations()
    {
        var tempTranslations = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var assembly = typeof(GeoIPService).Assembly;
        var rm = new ResourceManager("GeoIP.Resources.GeoIP", assembly);
        var cultures = new[] { "", "ar", "es", "fr" };

        foreach (var cultureName in cultures)
        {
            var culture = string.IsNullOrEmpty(cultureName)
                ? CultureInfo.InvariantCulture
                : new CultureInfo(cultureName);

            var set = rm.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
            if (set == null) continue;

            foreach (System.Collections.DictionaryEntry entry in set)
            {
                if (entry.Key is string isoCode && entry.Value is string translation)
                {
                    if (!tempTranslations.TryGetValue(isoCode, out var cultureMap))
                    {
                        cultureMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        tempTranslations[isoCode] = cultureMap;
                    }
                    cultureMap[cultureName] = translation;
                }
            }
        }

        var frozen = new Dictionary<string, FrozenDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (isoCode, cultureMap) in tempTranslations)
        {
            frozen[isoCode] = cultureMap.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        }

        _allTranslations = frozen.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    public static bool TryGetValue(string isoCode, out string? name)
    {
        if (!_allTranslations.TryGetValue(isoCode, out var cultureMap))
        {
            name = null;
            return false;
        }

        var uiCulture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (cultureMap.TryGetValue(uiCulture, out name))
            return true;

        var culture = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
        if (cultureMap.TryGetValue(culture, out name))
            return true;

        if (cultureMap.TryGetValue("", out name))
            return true;

        name = null;
        return false;
    }
}
