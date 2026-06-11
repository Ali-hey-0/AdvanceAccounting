using Microsoft.Maui.ApplicationModel;

#if WINDOWS
using Microsoft.UI.Windowing;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;
#endif

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class WindowService : IWindowService
{
    private const int NormalWidth = 1280;
    private const int NormalHeight = 800;
    private Window? _window;
    private AppWindowMode _modeBeforeFullScreen =
        AppWindowMode.Normal;

#if WINDOWS
    private const uint WmGetMinMaxInfo = 0x0024;
    private const uint WmNcLButtonDown = 0x00A1;
    private const nuint HtCaption = 2;
    private static readonly nuint SubclassId = 0x41414343;
    private AppWindow? _appWindow;
    private nint _windowHandle;
    private WindowSubclassProc? _subclassProc;
    private bool _initialStateApplied;
#endif

    public event Action? ModeChanged;

    public bool IsSupported => OperatingSystem.IsWindows();

    public AppWindowMode CurrentMode { get; private set; } =
        AppWindowMode.Normal;

    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (ReferenceEquals(_window, window))
        {
            return;
        }

        if (_window is not null)
        {
            _window.HandlerChanged -= HandleWindowHandlerChanged;
        }

        _window = window;
        _window.HandlerChanged += HandleWindowHandlerChanged;
        ConfigureNativeWindow();
    }

    public Task ToggleFullScreenAsync()
    {
        if (CurrentMode == AppWindowMode.FullScreen)
        {
            return _modeBeforeFullScreen == AppWindowMode.Maximized
                ? MaximizeAsync()
                : RestoreAsync();
        }

        return ExecuteOnMainThreadAsync(() =>
        {
#if WINDOWS
            _modeBeforeFullScreen = CurrentMode;
            var appWindow = RequireAppWindow();
            appWindow.SetPresenter(
                AppWindowPresenterKind.FullScreen);
            SetCurrentMode(AppWindowMode.FullScreen);
#else
            ThrowPlatformNotSupported();
#endif
        });
    }

    public Task MaximizeAsync()
    {
        return ExecuteOnMainThreadAsync(() =>
        {
#if WINDOWS
            var presenter = GetOverlappedPresenter();
            presenter.Maximize();
            SetCurrentMode(AppWindowMode.Maximized);
#else
            ThrowPlatformNotSupported();
#endif
        });
    }

    public Task ToggleMaximizeAsync()
    {
        return CurrentMode == AppWindowMode.Maximized
            ? RestoreAsync()
            : MaximizeAsync();
    }

    public Task MinimizeAsync()
    {
        return ExecuteOnMainThreadAsync(() =>
        {
#if WINDOWS
            var presenter = GetOverlappedPresenter();
            presenter.Minimize();
            SetCurrentMode(AppWindowMode.Minimized);
#else
            ThrowPlatformNotSupported();
#endif
        });
    }

    public Task RestoreAsync()
    {
        return ExecuteOnMainThreadAsync(() =>
        {
#if WINDOWS
            var appWindow = RequireAppWindow();
            var presenter = GetOverlappedPresenter();
            presenter.Restore();
            CenterNormalWindow(appWindow, _windowHandle);
            SetCurrentMode(AppWindowMode.Normal);
#else
            ThrowPlatformNotSupported();
#endif
        });
    }

    public Task BeginDragAsync()
    {
        return ExecuteOnMainThreadAsync(() =>
        {
#if WINDOWS
            if (_windowHandle == nint.Zero)
            {
                ConfigureNativeWindow();
            }

            if (_windowHandle == nint.Zero)
            {
                throw new InvalidOperationException(
                    "The native application window is not ready.");
            }

            ReleaseCapture();
            SendMessage(
                _windowHandle,
                WmNcLButtonDown,
                HtCaption,
                nint.Zero);
#else
            ThrowPlatformNotSupported();
#endif
        });
    }

    public Task CloseAsync()
    {
        return ExecuteOnMainThreadAsync(() =>
        {
            var window = _window ??
                throw new InvalidOperationException(
                    "The application window is not ready.");
#if WINDOWS
            _appWindow?.Destroy();
#else
            Application.Current?.Quit();
#endif
        });
    }

    private void HandleWindowHandlerChanged(
        object? sender,
        EventArgs eventArgs)
    {
        ConfigureNativeWindow();
    }

    private void ConfigureNativeWindow()
    {
#if WINDOWS
        if (_window?.Handler?.PlatformView is not
            Microsoft.UI.Xaml.Window nativeWindow)
        {
            return;
        }

        var windowHandle = WindowNative.GetWindowHandle(nativeWindow);

        if (windowHandle == nint.Zero)
        {
            return;
        }

        var windowId =
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(
                windowHandle);
        _appWindow = AppWindow.GetFromWindowId(windowId);
        _windowHandle = windowHandle;

        ConfigureOverlappedPresenter(_appWindow);
        InstallMinimumSizeHook();

        if (!_initialStateApplied &&
            _appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.Maximize();
            SetCurrentMode(AppWindowMode.Maximized);
            _initialStateApplied = true;
        }
#endif
    }

    private Task ExecuteOnMainThreadAsync(Action action)
    {
        if (!IsSupported)
        {
            throw new PlatformNotSupportedException(
                "Native window controls are only available on Windows.");
        }

        return MainThread.InvokeOnMainThreadAsync(action);
    }

#if WINDOWS
    private AppWindow RequireAppWindow()
    {
        if (_appWindow is null)
        {
            ConfigureNativeWindow();
        }

        return _appWindow ??
            throw new InvalidOperationException(
                "The native application window is not ready.");
    }

    private OverlappedPresenter GetOverlappedPresenter()
    {
        var appWindow = RequireAppWindow();

        if (appWindow.Presenter.Kind !=
            AppWindowPresenterKind.Overlapped)
        {
            appWindow.SetPresenter(
                AppWindowPresenterKind.Overlapped);
        }

        var presenter =
            appWindow.Presenter as OverlappedPresenter ??
            throw new InvalidOperationException(
                "The Windows overlapped presenter is unavailable.");

        ConfigureOverlappedPresenter(appWindow);
        return presenter;
    }

    private static void ConfigureOverlappedPresenter(
        AppWindow appWindow)
    {
        if (appWindow.Presenter is not
            OverlappedPresenter presenter)
        {
            return;
        }

        presenter.IsResizable = true;
        presenter.IsMaximizable = true;
        presenter.IsMinimizable = true;
        presenter.IsAlwaysOnTop = false;
        presenter.SetBorderAndTitleBar(false, false);
    }

    private void SetCurrentMode(AppWindowMode mode)
    {
        if (CurrentMode == mode)
        {
            return;
        }

        CurrentMode = mode;
        ModeChanged?.Invoke();
    }

    private static void CenterNormalWindow(
        AppWindow appWindow,
        nint windowHandle)
    {
        var displayArea = DisplayArea.GetFromWindowId(
            appWindow.Id,
            DisplayAreaFallback.Primary);
        var workArea = displayArea.WorkArea;
        var dpi = GetDpiForWindow(windowHandle);
        var scale = dpi <= 0 ? 1d : dpi / 96d;
        var desiredWidth =
            (int)Math.Round(NormalWidth * scale);
        var desiredHeight =
            (int)Math.Round(NormalHeight * scale);
        var width = Math.Min(desiredWidth, workArea.Width);
        var height = Math.Min(desiredHeight, workArea.Height);
        var x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
        var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);

        appWindow.MoveAndResize(
            new RectInt32(x, y, width, height));
    }

    private void InstallMinimumSizeHook()
    {
        if (_windowHandle == nint.Zero ||
            _subclassProc is not null)
        {
            return;
        }

        _subclassProc = HandleNativeWindowMessage;

        if (!SetWindowSubclass(
                _windowHandle,
                _subclassProc,
                SubclassId,
                0))
        {
            _subclassProc = null;
        }
    }

    private nint HandleNativeWindowMessage(
        nint windowHandle,
        uint message,
        nuint wParam,
        nint lParam,
        nuint subclassId,
        nuint referenceData)
    {
        if (message == WmGetMinMaxInfo)
        {
            var minMaxInfo =
                Marshal.PtrToStructure<MinMaxInfo>(lParam);
            var dpi = GetDpiForWindow(windowHandle);
            var scale = dpi <= 0 ? 1d : dpi / 96d;

            minMaxInfo.MinTrackSize.X =
                (int)Math.Round(NormalWidth * scale);
            minMaxInfo.MinTrackSize.Y =
                (int)Math.Round(NormalHeight * scale);

            Marshal.StructureToPtr(
                minMaxInfo,
                lParam,
                false);
        }

        return DefSubclassProc(
            windowHandle,
            message,
            wParam,
            lParam);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint WindowSubclassProc(
        nint windowHandle,
        uint message,
        nuint wParam,
        nint lParam,
        nuint subclassId,
        nuint referenceData);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [DllImport(
        "comctl32.dll",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(
        nint windowHandle,
        WindowSubclassProc subclassProc,
        nuint subclassId,
        nuint referenceData);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(
        nint windowHandle,
        uint message,
        nuint wParam,
        nint lParam);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint windowHandle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern nint SendMessage(
        nint windowHandle,
        uint message,
        nuint wParam,
        nint lParam);
#else
    private static void ThrowPlatformNotSupported()
    {
        throw new PlatformNotSupportedException(
            "Native window controls are only available on Windows.");
    }
#endif
}
