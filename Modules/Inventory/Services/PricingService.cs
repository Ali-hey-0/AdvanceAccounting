namespace AdvancedAccounting.Modules.Inventory.Services;

public sealed class PricingService
{
    private const string MarkupPreferenceKey =
        "advanced-accounting.default-markup-percentage";
    private const double DefaultMarkupPercentage = 20d;

    public double CurrentDefaultMarkupPercentage
    {
        get
        {
            var value = Preferences.Default.Get(
                MarkupPreferenceKey,
                DefaultMarkupPercentage);

            return IsValidMargin(value)
                ? value
                : DefaultMarkupPercentage;
        }
    }

    public decimal SuggestPrice(
        decimal purchasePrice,
        double marginPercentage)
    {
        if (purchasePrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(purchasePrice),
                "Purchase price cannot be negative.");
        }

        if (!IsValidMargin(marginPercentage))
        {
            throw new ArgumentOutOfRangeException(
                nameof(marginPercentage),
                "Margin percentage must be a finite non-negative number.");
        }

        var multiplier =
            1m + Convert.ToDecimal(marginPercentage) / 100m;

        return decimal.Round(
            purchasePrice * multiplier,
            2,
            MidpointRounding.AwayFromZero);
    }

    public Task SetDefaultMarginAsync(double marginPercentage)
    {
        if (!IsValidMargin(marginPercentage))
        {
            throw new ArgumentOutOfRangeException(
                nameof(marginPercentage),
                "Margin percentage must be a finite non-negative number.");
        }

        Preferences.Default.Set(
            MarkupPreferenceKey,
            marginPercentage);
        return Task.CompletedTask;
    }

    private static bool IsValidMargin(double value)
    {
        return !double.IsNaN(value) &&
               !double.IsInfinity(value) &&
               value >= 0d;
    }
}
