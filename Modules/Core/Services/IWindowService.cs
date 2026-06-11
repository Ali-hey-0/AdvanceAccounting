namespace AdvancedAccounting.Modules.Core.Services;

public enum AppWindowMode
{
    Normal = 1,
    Maximized = 2,
    FullScreen = 3,
    Minimized = 4
}

public interface IWindowService
{
    event Action? ModeChanged;

    bool IsSupported { get; }

    AppWindowMode CurrentMode { get; }

    void Attach(Window window);

    Task ToggleFullScreenAsync();

    Task MaximizeAsync();

    Task ToggleMaximizeAsync();

    Task MinimizeAsync();

    Task RestoreAsync();

    Task BeginDragAsync();

    Task CloseAsync();
}
