using System.Globalization;

namespace AdvancedAccounting.Modules.Core.Utils;

public static class LocalizationExtensions
{
    private static readonly char[] PersianDigits =
        ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];
    private static readonly char[] ArabicDigits =
        ['٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩'];

    public static string ToLocalizedDigits(
        this string input,
        string culture)
    {
        ArgumentNullException.ThrowIfNull(input);

        var normalizedCulture = NormalizeCulture(culture);

        if (normalizedCulture is not ("fa" or "ar"))
        {
            return input;
        }

        return string.Create(
            input.Length,
            (Input: input, Culture: normalizedCulture),
            static (destination, state) =>
            {
                var digits = state.Culture == "fa"
                    ? PersianDigits
                    : ArabicDigits;

                for (var index = 0; index < state.Input.Length; index++)
                {
                    var character = state.Input[index];
                    destination[index] = character is >= '0' and <= '9'
                        ? digits[character - '0']
                        : character;
                }
            });
    }

    public static string ToLocalizedDate(
        this DateTime date,
        string culture,
        string? calendarType = null)
    {
        var normalizedCulture = NormalizeCulture(culture);
        var normalizedCalendar = calendarType?.Trim();
        string formattedDate;

        if (string.Equals(
                normalizedCalendar,
                "Hijri",
                StringComparison.OrdinalIgnoreCase))
        {
            var calendar = new HijriCalendar();
            formattedDate = string.Format(
                CultureInfo.InvariantCulture,
                "{0:0000}/{1:00}/{2:00}",
                calendar.GetYear(date),
                calendar.GetMonth(date),
                calendar.GetDayOfMonth(date));
        }
        else if (string.Equals(
                normalizedCalendar,
                "Jalali",
                StringComparison.OrdinalIgnoreCase) ||
            normalizedCulture == "fa")
        {
            var calendar = new PersianCalendar();
            formattedDate = string.Format(
                CultureInfo.InvariantCulture,
                "{0:0000}/{1:00}/{2:00}",
                calendar.GetYear(date),
                calendar.GetMonth(date),
                calendar.GetDayOfMonth(date));
        }
        else if (normalizedCulture == "tr")
        {
            formattedDate = date.ToString(
                "dd/MM/yyyy",
                CultureInfo.GetCultureInfo("tr-TR"));
        }
        else if (normalizedCulture == "ar")
        {
            formattedDate = date.ToString(
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture);
        }
        else
        {
            formattedDate = date.ToString(
                "MM/dd/yyyy",
                CultureInfo.GetCultureInfo("en-US"));
        }

        return formattedDate.ToLocalizedDigits(normalizedCulture);
    }

    private static string NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return "en";
        }

        var separatorIndex = culture.IndexOfAny(['-', '_']);
        var language = separatorIndex >= 0
            ? culture[..separatorIndex]
            : culture;

        return language.Trim().ToLowerInvariant();
    }
}
