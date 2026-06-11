using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class RegionService
{
    private const string RegionPreferenceKey =
        "advanced-accounting.region";
    private const string LegacyLanguagePreferenceKey =
        "advanced-accounting.language";

    private static readonly IReadOnlyDictionary<
        RegionType,
        RegionalSettings> Profiles =
        BuildProfiles();

    private readonly SemaphoreSlim _transitionGate = new(1, 1);
    private RegionalSettings _currentSettings;

    public RegionService()
    {
        var savedRegion = ReadPreference(
            RegionPreferenceKey,
            string.Empty);

        _currentSettings = TryParseRegion(
                savedRegion,
                out var region)
            ? GetProfile(region)
            : GetProfile(GetLegacyRegion());
    }

    public event Action? OnRegionChanged;

    public RegionalSettings CurrentSettings =>
        _currentSettings.Clone();

    public RegionType CurrentRegion =>
        _currentSettings.Region;

    public string LanguageCode =>
        _currentSettings.LanguageCode;

    public string CurrencySymbol =>
        _currentSettings.CurrencySymbol;

    public bool IsRtl =>
        _currentSettings.IsRtl;

    public string Direction =>
        IsRtl ? "rtl" : "ltr";

    public string CalendarType =>
        _currentSettings.CalendarType;

    public string FontFamily =>
        _currentSettings.FontFamily;

    public string FontCssClass =>
        IsRtl ? "font-vazir font-sans-fa" : "font-inter font-sans-en";

    public string CultureName =>
        _currentSettings.CultureName;

    public int CurrencyDecimalDigits =>
        _currentSettings.CurrencyDecimalDigits;

    public bool CurrencySymbolBeforeAmount =>
        _currentSettings.CurrencySymbolBeforeAmount;

    public async Task SetRegionAsync(RegionType region)
    {
        if (!Profiles.ContainsKey(region))
        {
            throw new ArgumentOutOfRangeException(
                nameof(region),
                region,
                "The selected region is not supported.");
        }

        await _transitionGate.WaitAsync();

        try
        {
            if (_currentSettings.Region == region)
            {
                return;
            }

            var nextSettings = GetProfile(region);

            Preferences.Default.Set(
                RegionPreferenceKey,
                region.ToString());

            _currentSettings = nextSettings;
        }
        finally
        {
            _transitionGate.Release();
        }

        OnRegionChanged?.Invoke();
    }

    public Task SetLanguageRegionAsync(string languageCode)
    {
        return SetRegionAsync(MapLanguageToRegion(languageCode));
    }

    public RegionalSettings GetSettings(RegionType region)
    {
        if (!Profiles.ContainsKey(region))
        {
            throw new ArgumentOutOfRangeException(
                nameof(region),
                region,
                "The selected region is not supported.");
        }

        return GetProfile(region);
    }

    public static RegionType MapLanguageToRegion(string? languageCode)
    {
        return NormalizeLanguage(languageCode) switch
        {
            "fa" => RegionType.Iran,
            "tr" => RegionType.Turkey,
            "ar" => RegionType.SaudiArabia,
            _ => RegionType.Usa
        };
    }

    private RegionType GetLegacyRegion()
    {
        var legacyLanguage = ReadPreference(
            LegacyLanguagePreferenceKey,
            "en");

        return MapLanguageToRegion(legacyLanguage);
    }

    private static string ReadPreference(
        string key,
        string defaultValue)
    {
        try
        {
            return Preferences.Default.Get(key, defaultValue);
        }
        catch
        {
            return defaultValue;
        }
    }

    private static RegionalSettings GetProfile(RegionType region)
    {
        return Profiles[region].Clone();
    }

    private static bool TryParseRegion(
        string? value,
        out RegionType region)
    {
        return Enum.TryParse(
                   value,
                   ignoreCase: true,
                   out region) &&
               Profiles.ContainsKey(region);
    }

    private static string NormalizeLanguage(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return "en";
        }

        var separatorIndex = languageCode.IndexOfAny(['-', '_']);
        var language = separatorIndex >= 0
            ? languageCode[..separatorIndex]
            : languageCode;

        return language.Trim().ToLowerInvariant();
    }

    private static IReadOnlyDictionary<
        RegionType,
        RegionalSettings> BuildProfiles()
    {
        return new Dictionary<RegionType, RegionalSettings>
        {
            [RegionType.Iran] = new()
            {
                Region = RegionType.Iran,
                LanguageCode = "fa",
                CurrencySymbol = "تومان",
                IsRtl = true,
                CalendarType = "Jalali",
                FontFamily = "Vazirmatn",
                CultureName = "fa-IR",
                CurrencyDecimalDigits = 0,
                CurrencySymbolBeforeAmount = false
            },
            [RegionType.Usa] = new()
            {
                Region = RegionType.Usa,
                LanguageCode = "en",
                CurrencySymbol = "$",
                IsRtl = false,
                CalendarType = "Gregorian",
                FontFamily = "Inter",
                CultureName = "en-US",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = true
            },
            [RegionType.Turkey] = new()
            {
                Region = RegionType.Turkey,
                LanguageCode = "tr",
                CurrencySymbol = "₺",
                IsRtl = false,
                CalendarType = "Gregorian",
                FontFamily = "Inter",
                CultureName = "tr-TR",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = false
            },
            [RegionType.SaudiArabia] = new()
            {
                Region = RegionType.SaudiArabia,
                LanguageCode = "ar",
                CurrencySymbol = "ر.س",
                IsRtl = true,
                CalendarType = "Gregorian",
                FontFamily = "Vazirmatn",
                CultureName = "ar-SA",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = false
            }
        };
    }
}
