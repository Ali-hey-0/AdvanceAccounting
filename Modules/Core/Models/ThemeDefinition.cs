namespace AdvancedAccounting.Modules.Core.Models;

public sealed class ThemeDefinition
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string PrimaryColor { get; set; } = "#4f46e5";

    public string BgColor { get; set; } = "#f8fafc";

    public string SurfaceColor { get; set; } = "#ffffff";

    public string TextColor { get; set; } = "#0f172a";

    public bool IsPremium { get; set; }

    public ThemeDefinition Clone()
    {
        return new ThemeDefinition
        {
            Id = Id,
            Name = Name,
            PrimaryColor = PrimaryColor,
            BgColor = BgColor,
            SurfaceColor = SurfaceColor,
            TextColor = TextColor,
            IsPremium = IsPremium
        };
    }
}
