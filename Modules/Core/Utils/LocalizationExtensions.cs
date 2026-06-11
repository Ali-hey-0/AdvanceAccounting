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
        string? calendarType = null,
        string format = "yyyy/MM/dd")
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
            formattedDate = FormatCalendarDate(
                calendar.GetYear(date),
                calendar.GetMonth(date),
                calendar.GetDayOfMonth(date),
                format);
        }
        else if (string.Equals(
                normalizedCalendar,
                "Jalali",
                StringComparison.OrdinalIgnoreCase) ||
            normalizedCulture == "fa")
        {
            var calendar = new PersianCalendar();
            formattedDate = FormatCalendarDate(
                calendar.GetYear(date),
                calendar.GetMonth(date),
                calendar.GetDayOfMonth(date),
                format);
        }
        else if (normalizedCulture == "tr")
        {
            formattedDate = date.ToString(
                GetGregorianFormat(format, "dd/MM/yyyy"),
                CultureInfo.GetCultureInfo("tr-TR"));
        }
        else if (normalizedCulture == "ar")
        {
            formattedDate = date.ToString(
                GetGregorianFormat(format, "dd/MM/yyyy"),
                CultureInfo.InvariantCulture);
        }
        else
        {
            formattedDate = date.ToString(
                GetGregorianFormat(format, "MM/dd/yyyy"),
                CultureInfo.GetCultureInfo("en-US"));
        }

        return formattedDate.ToLocalizedDigits(normalizedCulture);
    }

    public static bool TryParseLocalizedDate(
        string? input,
        string culture,
        string? calendarType,
        out DateTime date)
    {
        date = default;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var normalizedInput = input
            .Trim()
            .ToAsciiDigits()
            .Replace('-', '/')
            .Replace('.', '/');
        var normalizedCulture = NormalizeCulture(culture);
        var usesJalali =
            string.Equals(
                calendarType,
                "Jalali",
                StringComparison.OrdinalIgnoreCase) ||
            normalizedCulture == "fa";

        if (usesJalali)
        {
            var parts = normalizedInput.Split(
                '/',
                StringSplitOptions.TrimEntries |
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 3 ||
                !int.TryParse(parts[0], out var year) ||
                !int.TryParse(parts[1], out var month) ||
                !int.TryParse(parts[2], out var day))
            {
                return false;
            }

            try
            {
                date = new PersianCalendar().ToDateTime(
                    year,
                    month,
                    day,
                    0,
                    0,
                    0,
                    0);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        var acceptedFormats = new[]
        {
            "yyyy/MM/dd",
            "yyyy-MM-dd",
            "dd/MM/yyyy",
            "MM/dd/yyyy"
        };

        return DateTime.TryParseExact(
                   normalizedInput,
                   acceptedFormats,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.AllowWhiteSpaces,
                   out date) ||
               DateTime.TryParse(
                   normalizedInput,
                   CultureInfo.GetCultureInfo(
                       normalizedCulture switch
                       {
                           "tr" => "tr-TR",
                           "ar" => "ar-SA",
                           _ => "en-US"
                       }),
                   DateTimeStyles.AllowWhiteSpaces,
                   out date);
    }

    public static string ToAsciiDigits(this string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return string.Create(
            input.Length,
            input,
            static (destination, source) =>
            {
                for (var index = 0; index < source.Length; index++)
                {
                    destination[index] = source[index] switch
                    {
                        >= '۰' and <= '۹' =>
                            (char)('0' + source[index] - '۰'),
                        >= '٠' and <= '٩' =>
                            (char)('0' + source[index] - '٠'),
                        _ => source[index]
                    };
                }
            });
    }

    private static string FormatCalendarDate(
        int year,
        int month,
        int day,
        string format)
    {
        return format switch
        {
            "MM/dd" or "MM/dd/yyyy" =>
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:00}/{1:00}",
                    month,
                    day),
            "dd/MM" or "dd/MM/yyyy" =>
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:00}/{1:00}",
                    day,
                    month),
            "yyyy/MM" =>
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:0000}/{1:00}",
                    year,
                    month),
            _ =>
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:0000}/{1:00}/{2:00}",
                    year,
                    month,
                    day)
        };
    }

    private static string GetGregorianFormat(
        string requestedFormat,
        string defaultFormat)
    {
        return requestedFormat switch
        {
            "MM/dd" => "MM/dd",
            "dd/MM" => "dd/MM",
            "yyyy/MM" => "yyyy/MM",
            "yyyy/MM/dd" => defaultFormat,
            _ => defaultFormat
        };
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
