using Microsoft.Maui.ApplicationModel;

#if WINDOWS
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;
#endif

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class WindowService(
    IAuthenticationService authenticationService)
    : IWindowService
{
    private const int NormalWidth = 1280;
    private const int NormalHeight = 800;
    private Window? _window;
    private AppWindowMode _modeBeforeFullScreen =
        AppWindowMode.Normal;

#if WINDOWS
    private const uint WmGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 0x00000002;
    private const uint WmNcLButtonDown = 0x00A1;
    private const nuint HtCaption = 2;
    private const int GwlStyle = -16;
    private const long WsCaption = 0x00C00000L;
    private const long WsSystemMenu = 0x00080000L;
    private const int DwmWindowAttributeBorderColor = 34;
    private const uint DwmColorNone = 0xFFFFFFFE;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private static readonly nuint SubclassId = 0x41414343;
    private AppWindow? _appWindow;
    private nint _windowHandle;
    private WindowSubclassProc? _subclassProc;
    private bool _initialStateApplied;
#endif

#if WINDOWS
    public event Action? ModeChanged;
#else
    public event Action? ModeChanged
    {
        add
        {
        }
        remove
        {
        }
    }
#endif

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
            _window.Created -= HandleWindowCreated;
            _window.Activated -= HandleWindowActivated;
        }

        _window = window;
        _window.HandlerChanged += HandleWindowHandlerChanged;
        _window.Created += HandleWindowCreated;
        _window.Activated += HandleWindowActivated;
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
            ConfigureBorderlessWindowStyle(_windowHandle);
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

    public async Task CloseAsync()
    {
        if (authenticationService.IsAuthenticated)
        {
            await authenticationService.LogoutAsync();
        }

        await ExecuteOnMainThreadAsync(() =>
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

    private void HandleWindowCreated(
        object? sender,
        EventArgs eventArgs)
    {
        ConfigureNativeWindow();
    }

    private void HandleWindowHandlerChanged(
        object? sender,
        EventArgs eventArgs)
    {
        ConfigureNativeWindow();
    }

    private void HandleWindowActivated(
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

        nativeWindow.ExtendsContentIntoTitleBar = false;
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

        AlignNativeContentWithWindowTop(
            nativeWindow.Content,
            _appWindow.TitleBar.Height);
        ConfigureNativeTitleBar(_appWindow);
        ConfigureOverlappedPresenter(_appWindow);
        InstallMinimumSizeHook();
        ConfigureBorderlessWindowStyle(windowHandle);

        if (!_initialStateApplied &&
            _appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.Maximize();
            ConfigureBorderlessWindowStyle(windowHandle);
            SetCurrentMode(AppWindowMode.Maximized);
            _initialStateApplied = true;
        }
#endif
    }

#if WINDOWS
    private static void AlignNativeContentWithWindowTop(
        object? nativeContent,
        int titleBarHeight)
    {
        if (nativeContent is Microsoft.UI.Xaml.FrameworkElement root)
        {
            root.Margin = new Microsoft.UI.Xaml.Thickness(
                0,
                -Math.Max(0, titleBarHeight),
                0,
                0);
            Canvas.SetZIndex(root, 0);
        }

        DisableNativeTitleBarPadding(nativeContent);
    }

    private static void DisableNativeTitleBarPadding(
        object? nativeContent)
    {
        if (nativeContent is not
            Microsoft.UI.Xaml.DependencyObject root)
        {
            return;
        }

        DisableNativeTitleBarPadding(root);
    }

    private static void DisableNativeTitleBarPadding(
        Microsoft.UI.Xaml.DependencyObject element)
    {
        if (element is NavigationView navigationView)
        {
            navigationView.IsTitleBarAutoPaddingEnabled = false;
            navigationView.Margin =
                new Microsoft.UI.Xaml.Thickness(0);
            navigationView.Padding =
                new Microsoft.UI.Xaml.Thickness(0);
        }

        var childCount = VisualTreeHelper.GetChildrenCount(element);

        for (var index = 0; index < childCount; index++)
        {
            DisableNativeTitleBarPadding(
                VisualTreeHelper.GetChild(element, index));
        }
    }
#endif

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
        ConfigureBorderlessWindowStyle(_windowHandle);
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

    private static void ConfigureNativeTitleBar(AppWindow appWindow)
    {
        if (!AppWindowTitleBar.IsCustomizationSupported())
        {
            return;
        }

        var titleBar = appWindow.TitleBar;
        var transparent = Microsoft.UI.Colors.Transparent;

        titleBar.ExtendsContentIntoTitleBar = false;
        titleBar.BackgroundColor = transparent;
        titleBar.InactiveBackgroundColor = transparent;
        titleBar.ButtonBackgroundColor = transparent;
        titleBar.ButtonInactiveBackgroundColor = transparent;
        titleBar.SetDragRectangles([]);
    }

    private static void ConfigureBorderlessWindowStyle(
        nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            return;
        }

        var currentStyle = GetWindowLongPtr(
            windowHandle,
            GwlStyle);
        var updatedStyle = new nint(
            (currentStyle.ToInt64() &
             ~WsCaption &
             ~WsSystemMenu));

        if (updatedStyle != currentStyle)
        {
            Marshal.SetLastPInvokeError(0);
            var previousStyle = SetWindowLongPtr(
                windowHandle,
                GwlStyle,
                updatedStyle);
            var error = Marshal.GetLastPInvokeError();

            if (previousStyle == nint.Zero &&
                error != 0)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Native caption removal failed with Win32 error {error}.");
            }
        }

        if (!SetWindowPos(
                windowHandle,
                nint.Zero,
                0,
                0,
                0,
                0,
                SwpNoSize |
                SwpNoMove |
                SwpNoZOrder |
                SwpNoActivate |
                SwpFrameChanged))
        {
            System.Diagnostics.Debug.WriteLine(
                "Native window frame refresh failed.");
        }

        var borderColor = DwmColorNone;
        _ = DwmSetWindowAttribute(
            windowHandle,
            DwmWindowAttributeBorderColor,
            ref borderColor,
            sizeof(uint));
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

            var monitor = MonitorFromWindow(
                windowHandle,
                MonitorDefaultToNearest);

            if (monitor != nint.Zero)
            {
                var monitorInfo = new MonitorInfo
                {
                    Size = Marshal.SizeOf<MonitorInfo>()
                };

                if (GetMonitorInfo(monitor, ref monitorInfo))
                {
                    var workArea = monitorInfo.WorkArea;
                    var monitorArea = monitorInfo.MonitorArea;

                    minMaxInfo.MaxPosition.X =
                        workArea.Left - monitorArea.Left;
                    minMaxInfo.MaxPosition.Y =
                        workArea.Top - monitorArea.Top;
                    minMaxInfo.MaxSize.X =
                        workArea.Right - workArea.Left;
                    minMaxInfo.MaxSize.Y =
                        workArea.Bottom - workArea.Top;
                    minMaxInfo.MaxTrackSize =
                        minMaxInfo.MaxSize;
                }
            }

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

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect MonitorArea;
        public NativeRect WorkArea;
        public uint Flags;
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
    private static extern nint MonitorFromWindow(
        nint windowHandle,
        uint flags);

    [DllImport(
        "user32.dll",
        CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(
        nint monitor,
        ref MonitorInfo monitorInfo);

    [DllImport(
        "user32.dll",
        EntryPoint = "GetWindowLongPtrW",
        SetLastError = true)]
    private static extern nint GetWindowLongPtr(
        nint windowHandle,
        int index);

    [DllImport(
        "user32.dll",
        EntryPoint = "SetWindowLongPtrW",
        SetLastError = true)]
    private static extern nint SetWindowLongPtr(
        nint windowHandle,
        int index,
        nint newValue);

    [DllImport(
        "user32.dll",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        nint windowHandle,
        nint insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        nint windowHandle,
        int attribute,
        ref uint attributeValue,
        int attributeSize);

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
