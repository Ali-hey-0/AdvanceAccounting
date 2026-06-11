namespace AdvancedAccounting.Modules.Core.Models;

public sealed class RegionalSettings
{
    public RegionType Region { get; set; }

    public string LanguageCode { get; set; } = "en";

    public string CurrencySymbol { get; set; } = "$";

    public bool IsRtl { get; set; }

    public string CalendarType { get; set; } = "Gregorian";

    public string FontFamily { get; set; } = "Inter";

    public string CultureName { get; set; } = "en-US";

    public int CurrencyDecimalDigits { get; set; } = 2;

    public bool CurrencySymbolBeforeAmount { get; set; } = true;

    public RegionalSettings Clone()
    {
        return new RegionalSettings
        {
            Region = Region,
            LanguageCode = LanguageCode,
            CurrencySymbol = CurrencySymbol,
            IsRtl = IsRtl,
            CalendarType = CalendarType,
            FontFamily = FontFamily,
            CultureName = CultureName,
            CurrencyDecimalDigits = CurrencyDecimalDigits,
            CurrencySymbolBeforeAmount = CurrencySymbolBeforeAmount
        };
    }
}
