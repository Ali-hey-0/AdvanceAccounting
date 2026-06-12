using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class RegionService
{
    public const string AccountingBaseCurrencyCode = "IRT";
    public const string AccountingBaseCurrencySymbol = "تومان";

    private const string RegionPreferenceKey =
        "advanced-accounting.region";
    private const string ExchangeRatePreferencePrefix =
        "advanced-accounting.exchange-rate.";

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

        var selectedRegion = TryParseRegion(
                savedRegion,
                out var region)
            ? region
            : RegionType.Iran;
        _currentSettings = GetProfile(selectedRegion);
        _currentSettings.BaseUnitsPerCurrencyUnit =
            ReadExchangeRate(selectedRegion);
    }

    public event Action? OnRegionChanged;

    public RegionalSettings CurrentSettings =>
        _currentSettings.Clone();

    public RegionType CurrentRegion =>
        _currentSettings.Region;

    public string CurrencySymbol =>
        _currentSettings.CurrencySymbol;

    public string CurrencyCode =>
        _currentSettings.CurrencyCode;

    public string CalendarType =>
        _currentSettings.CalendarType;

    public string CultureName =>
        _currentSettings.CultureName;

    public int CurrencyDecimalDigits =>
        _currentSettings.CurrencyDecimalDigits;

    public bool CurrencySymbolBeforeAmount =>
        _currentSettings.CurrencySymbolBeforeAmount;

    public decimal BaseUnitsPerCurrencyUnit =>
        _currentSettings.BaseUnitsPerCurrencyUnit;

    public bool IsAccountingBaseCurrencySelected =>
        _currentSettings.Region == RegionType.Iran;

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
            var nextSettings = GetProfile(region);
            nextSettings.BaseUnitsPerCurrencyUnit =
                ReadExchangeRate(region);

            if (_currentSettings.Region == region &&
                _currentSettings.BaseUnitsPerCurrencyUnit ==
                nextSettings.BaseUnitsPerCurrencyUnit)
            {
                return;
            }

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

    public async Task SetExchangeRateAsync(decimal exchangeRate)
    {
        if (IsAccountingBaseCurrencySelected)
        {
            exchangeRate = 1m;
        }

        if (exchangeRate <= 0m ||
            exchangeRate > 1_000_000_000_000m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(exchangeRate),
                "The exchange rate must be greater than zero.");
        }

        await _transitionGate.WaitAsync();

        try
        {
            WriteExchangeRate(
                _currentSettings.Region,
                exchangeRate);
            _currentSettings.BaseUnitsPerCurrencyUnit =
                exchangeRate;
        }
        finally
        {
            _transitionGate.Release();
        }

        OnRegionChanged?.Invoke();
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

        var profile = GetProfile(region);
        profile.BaseUnitsPerCurrencyUnit =
            ReadExchangeRate(region);
        return profile;
    }

    public decimal ConvertFromBase(decimal value)
    {
        return decimal.Round(
            value / BaseUnitsPerCurrencyUnit,
            Math.Max(2, CurrencyDecimalDigits),
            MidpointRounding.AwayFromZero);
    }

    public decimal ConvertToBase(decimal value)
    {
        return decimal.Round(
            value * BaseUnitsPerCurrencyUnit,
            2,
            MidpointRounding.AwayFromZero);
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

    private static decimal ReadExchangeRate(RegionType region)
    {
        if (region == RegionType.Iran)
        {
            return 1m;
        }

        var key = ExchangeRatePreferencePrefix + region;

        try
        {
            var rawValue = Preferences.Default.Get(key, "1");

            return decimal.TryParse(
                       rawValue,
                       System.Globalization.NumberStyles.Number,
                       System.Globalization.CultureInfo.InvariantCulture,
                       out var rate) &&
                   rate > 0m
                ? rate
                : 1m;
        }
        catch
        {
            return 1m;
        }
    }

    private static void WriteExchangeRate(
        RegionType region,
        decimal exchangeRate)
    {
        Preferences.Default.Set(
            ExchangeRatePreferencePrefix + region,
            exchangeRate.ToString(
                "0.############################",
                System.Globalization.CultureInfo.InvariantCulture));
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

    private static IReadOnlyDictionary<
        RegionType,
        RegionalSettings> BuildProfiles()
    {
        return new Dictionary<RegionType, RegionalSettings>
        {
            [RegionType.Iran] = new()
            {
                Region = RegionType.Iran,
                CurrencyCode = "IRT",
                CurrencySymbol = "تومان",
                CalendarType = "Jalali",
                CultureName = "fa-IR",
                CurrencyDecimalDigits = 0,
                CurrencySymbolBeforeAmount = false,
                BaseUnitsPerCurrencyUnit = 1m
            },
            [RegionType.Usa] = new()
            {
                Region = RegionType.Usa,
                CurrencyCode = "USD",
                CurrencySymbol = "$",
                CalendarType = "Gregorian",
                CultureName = "en-US",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = true,
                BaseUnitsPerCurrencyUnit = 1m
            },
            [RegionType.Turkey] = new()
            {
                Region = RegionType.Turkey,
                CurrencyCode = "TRY",
                CurrencySymbol = "₺",
                CalendarType = "Gregorian",
                CultureName = "tr-TR",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = false,
                BaseUnitsPerCurrencyUnit = 1m
            },
            [RegionType.SaudiArabia] = new()
            {
                Region = RegionType.SaudiArabia,
                CurrencyCode = "SAR",
                CurrencySymbol = "ر.س",
                CalendarType = "Gregorian",
                CultureName = "ar-SA",
                CurrencyDecimalDigits = 2,
                CurrencySymbolBeforeAmount = false,
                BaseUnitsPerCurrencyUnit = 1m
            }
        };
    }
}
