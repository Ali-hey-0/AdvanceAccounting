namespace AdvancedAccounting.Modules.Core.Services;

public sealed class LayoutService
{
    private const string SidebarPreferenceKey =
        "advanced-accounting.sidebar-collapsed";

    public LayoutService()
    {
        IsSidebarCollapsed = ReadPreference();
    }

    public event Action? LayoutChanged;

    public bool IsSidebarCollapsed { get; private set; }

    public Task ToggleSidebarAsync()
    {
        return SetSidebarCollapsedAsync(!IsSidebarCollapsed);
    }

    public Task SetSidebarCollapsedAsync(bool isCollapsed)
    {
        if (IsSidebarCollapsed == isCollapsed)
        {
            return Task.CompletedTask;
        }

        WritePreference(isCollapsed);
        IsSidebarCollapsed = isCollapsed;
        LayoutChanged?.Invoke();

        return Task.CompletedTask;
    }

    private static bool ReadPreference()
    {
        try
        {
            return Preferences.Default.Get(
                SidebarPreferenceKey,
                false);
        }
        catch
        {
            return false;
        }
    }

    private static void WritePreference(bool isCollapsed)
    {
        try
        {
            Preferences.Default.Set(
                SidebarPreferenceKey,
                isCollapsed);
        }
        catch
        {
        }
    }
}
