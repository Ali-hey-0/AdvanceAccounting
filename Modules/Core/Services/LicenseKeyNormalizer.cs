using System.Text;

namespace AdvancedAccounting.Modules.Core.Services;

public static class LicenseKeyNormalizer
{
    private const int MaximumKeyLength = 4096;

    public static string Normalize(string? licenseKey)
    {
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return string.Empty;
        }

        var normalized = licenseKey
            .Normalize(NormalizationForm.FormKC)
            .Trim()
            .Trim('"', '\'', '\uFEFF');
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (char.IsWhiteSpace(character) ||
                character is '\uFEFF' or '\u200B' or '\u200C' or
                    '\u200D' or '\u2060')
            {
                continue;
            }

            builder.Append(character);

            if (builder.Length > MaximumKeyLength)
            {
                throw new ArgumentException(
                    "The license key exceeds the supported length.",
                    nameof(licenseKey));
            }
        }

        return builder.ToString();
    }
}
