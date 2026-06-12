using System.Text.RegularExpressions;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.JSInterop;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed partial class ThemeService
{
    private const string ThemePreferenceKey =
        "advanced-accounting.theme";
    private const string DefaultThemeId = "light";

    private static readonly IReadOnlyList<ThemeDefinition>
        PresetThemes =
        [
            new()
            {
                Id = "light",
                Name = "Light",
                PrimaryColor = "#4f46e5",
                BgColor = "#f8fafc",
                SurfaceColor = "#ffffff",
                TextColor = "#0f172a",
                IsPremium = false
            },
            new()
            {
                Id = "dark",
                Name = "Dark",
                PrimaryColor = "#818cf8",
                BgColor = "#0f172a",
                SurfaceColor = "#1e293b",
                TextColor = "#f8fafc",
                IsPremium = false
            },
            new()
            {
                Id = "midnight",
                Name = "Midnight",
                PrimaryColor = "#8b5cf6",
                BgColor = "#020617",
                SurfaceColor = "#0f172a",
                TextColor = "#e2e8f0",
                IsPremium = true
            },
            new()
            {
                Id = "emerald",
                Name = "Emerald",
                PrimaryColor = "#059669",
                BgColor = "#ecfdf5",
                SurfaceColor = "#ffffff",
                TextColor = "#064e3b",
                IsPremium = true
            },
            new()
            {
                Id = "sunset",
                Name = "Sunset",
                PrimaryColor = "#ea580c",
                BgColor = "#fff7ed",
                SurfaceColor = "#ffffff",
                TextColor = "#431407",
                IsPremium = true
            }
        ];

    private readonly IJSRuntime _jsRuntime;
    private readonly ILicenseValidator _licenseValidator;
    private readonly SemaphoreSlim _applyGate = new(1, 1);
    private ThemeDefinition _currentTheme;
    private bool _isInitialized;

    public ThemeService(
        IJSRuntime jsRuntime,
        ILicenseValidator licenseValidator)
    {
        _jsRuntime = jsRuntime;
        _licenseValidator = licenseValidator;
        var preferredTheme = FindTheme(ReadThemeId());
        _currentTheme = IsThemeAvailable(preferredTheme)
            ? preferredTheme.Clone()
            : FindTheme(DefaultThemeId).Clone();
    }

    public event Action? ThemeChanged;

    public IReadOnlyList<ThemeDefinition> Themes =>
        PresetThemes
            .Select(theme => theme.Clone())
            .ToArray();

    public ThemeDefinition CurrentTheme =>
        _currentTheme.Clone();

    public bool IsThemeAvailable(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return !theme.IsPremium ||
               _licenseValidator.HasPremiumAccess;
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
        {
            return;
        }

        await ApplyThemeCoreAsync(
            _currentTheme,
            persistPreference: false,
            notifyListeners: false);
        _isInitialized = true;
    }

    public Task ApplyThemeAsync(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        return ApplyThemeCoreAsync(
            theme,
            persistPreference: true,
            notifyListeners: true);
    }

    public Task ApplyThemeAsync(string themeId)
    {
        return ApplyThemeAsync(FindTheme(themeId));
    }

    public async Task ToggleLightDarkAsync()
    {
        var nextThemeId =
            _currentTheme.Id.Equals(
                "dark",
                StringComparison.OrdinalIgnoreCase) ||
            _currentTheme.Id.Equals(
                "midnight",
                StringComparison.OrdinalIgnoreCase)
                ? "light"
                : "dark";

        await ApplyThemeAsync(nextThemeId);
    }

    private async Task ApplyThemeCoreAsync(
        ThemeDefinition theme,
        bool persistPreference,
        bool notifyListeners)
    {
        ValidateTheme(theme);

        if (!IsThemeAvailable(theme))
        {
            throw new InvalidOperationException(
                "A Premium license is required for this theme.");
        }

        await _applyGate.WaitAsync();

        try
        {
            var nextTheme = theme.Clone();

            await _jsRuntime.InvokeVoidAsync(
                "erpShell.applyTheme",
                nextTheme);

            if (persistPreference)
            {
                WriteThemeId(nextTheme.Id);
            }

            _currentTheme = nextTheme;
        }
        finally
        {
            _applyGate.Release();
        }

        if (notifyListeners)
        {
            ThemeChanged?.Invoke();
        }
    }

    private static ThemeDefinition FindTheme(string? themeId)
    {
        return PresetThemes.FirstOrDefault(
                   theme => theme.Id.Equals(
                       themeId,
                       StringComparison.OrdinalIgnoreCase)) ??
               PresetThemes.First(
                   theme => theme.Id == DefaultThemeId);
    }

    private static string ReadThemeId()
    {
        try
        {
            return Preferences.Default.Get(
                ThemePreferenceKey,
                DefaultThemeId);
        }
        catch
        {
            return DefaultThemeId;
        }
    }

    private static void WriteThemeId(string themeId)
    {
        try
        {
            Preferences.Default.Set(
                ThemePreferenceKey,
                themeId);
        }
        catch
        {
        }
    }

    private static void ValidateTheme(ThemeDefinition theme)
    {
        if (string.IsNullOrWhiteSpace(theme.Id) ||
            string.IsNullOrWhiteSpace(theme.Name))
        {
            throw new ArgumentException(
                "Theme id and name are required.",
                nameof(theme));
        }

        if (!ThemeIdPattern().IsMatch(theme.Id))
        {
            throw new ArgumentException(
                "Theme id may contain lowercase letters, numbers, and hyphens only.",
                nameof(theme));
        }

        ValidateColor(theme.PrimaryColor, nameof(theme.PrimaryColor));
        ValidateColor(theme.BgColor, nameof(theme.BgColor));
        ValidateColor(theme.SurfaceColor, nameof(theme.SurfaceColor));
        ValidateColor(theme.TextColor, nameof(theme.TextColor));
    }

    private static void ValidateColor(
        string color,
        string propertyName)
    {
        if (!HexColorPattern().IsMatch(color))
        {
            throw new ArgumentException(
                $"{propertyName} must be a valid CSS hex color.",
                propertyName);
        }
    }

    [GeneratedRegex(
        "^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$",
        RegexOptions.CultureInvariant)]
    private static partial Regex HexColorPattern();

    [GeneratedRegex(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ThemeIdPattern();
}
