namespace AdvancedAccounting.Modules.Core.Models;

public sealed class RegionalSettings
{
    public RegionType Region { get; set; }

    public string CurrencyCode { get; set; } = "USD";

    public string CurrencySymbol { get; set; } = "$";

    public string CalendarType { get; set; } = "Gregorian";

    public string CultureName { get; set; } = "en-US";

    public int CurrencyDecimalDigits { get; set; } = 2;

    public bool CurrencySymbolBeforeAmount { get; set; } = true;

    public decimal BaseUnitsPerCurrencyUnit { get; set; } = 1m;

    public RegionalSettings Clone()
    {
        return new RegionalSettings
        {
            Region = Region,
            CurrencyCode = CurrencyCode,
            CurrencySymbol = CurrencySymbol,
            CalendarType = CalendarType,
            CultureName = CultureName,
            CurrencyDecimalDigits = CurrencyDecimalDigits,
            CurrencySymbolBeforeAmount = CurrencySymbolBeforeAmount,
            BaseUnitsPerCurrencyUnit = BaseUnitsPerCurrencyUnit
        };
    }
}
