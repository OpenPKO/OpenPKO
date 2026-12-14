using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Core;

namespace Top.Client.Features.Settings;

public partial class MainWindow : Node
{
    private const string WaylandDisplayServerName = "Wayland";

    private static readonly Vector2I MinimumWindowSize = new Vector2I(800, 600);

    private static readonly IReadOnlyList<Vector2I> AllWindowSizes =
    [
        new Vector2I(800, 600), new Vector2I(1024, 768), new Vector2I(1280, 720), new Vector2I(1280, 800),
        new Vector2I(1280, 1024), new Vector2I(1366, 768), new Vector2I(1440, 1080), new Vector2I(1600, 900),
        new Vector2I(1600, 1200), new Vector2I(1680, 1050), new Vector2I(1920, 1080), new Vector2I(1920, 1200),
        new Vector2I(2560, 1080), new Vector2I(2560, 1440), new Vector2I(2560, 1600), new Vector2I(3440, 1440),
        new Vector2I(3840, 1600), new Vector2I(3840, 2160), new Vector2I(5120, 1440), new Vector2I(5120, 2160),
        new Vector2I(5120, 2880)
    ];

    private ClientSettings _settings = null!;

    private Window _window = null!;

    private WindowMode? _triedWindowMode;

    private bool _isVsyncDisabledForRun;

    private bool _areFpsLimitsIgnored;

    private bool _isFocused = true;

    public event Action? WindowModeChanged;

    public WindowMode WindowMode => ReplaceUnavailable(_triedWindowMode ?? _settings.WindowMode);

    public bool IsWindowed => WindowMode == WindowMode.Windowed;

    public bool IsTryingWindowMode => _triedWindowMode != null;

    public IReadOnlyList<Vector2I> WindowSizes
    {
        get
        {
            var freeArea = FreeArea;

            return [.. AllWindowSizes.Where(size => size.X <= freeArea.X && size.Y <= freeArea.Y)];
        }
    }

    public bool CanChangeWindow => !Engine.IsEmbeddedInEditor();

    public bool CanChooseBorderless => !IsWayland;

    public bool CanChooseDisplay => CanChangeWindow && !IsWayland && DisplayCount > 1;

    public int DisplayCount => DisplayServer.GetScreenCount();

    public int DisplayIndex => _settings.DisplayIndex is { } index && index >= 0 && index < DisplayCount
        ? index
        : DisplayServer.GetPrimaryScreen();

    public IReadOnlyList<FpsLimit> FpsLimits
    {
        get
        {
            var refreshRate = RefreshRate;

            return
            [
                .. Enum.GetValues<FpsLimit>()
                    .Where(limit => limit == FpsLimit.None || refreshRate == null || (int)limit <= refreshRate)
                    .OrderBy(limit => limit == FpsLimit.None)
                    .ThenBy(limit => limit)
            ];
        }
    }

    public FpsLimit FpsLimit
    {
        get
        {
            var fpsLimits = FpsLimits;

            return fpsLimits.Contains(_settings.FpsLimit)
                ? _settings.FpsLimit
                : fpsLimits.LastOrDefault(limit => limit != FpsLimit.None, FpsLimit.None);
        }
    }

    private static bool IsWayland => DisplayServer.GetName() == WaylandDisplayServerName;

    private Rect2I UsableRect => DisplayServer.ScreenGetUsableRect(DisplayIndex);

    private int? RefreshRate
    {
        get
        {
            var refreshRate = DisplayServer.ScreenGetRefreshRate(DisplayIndex);

            return refreshRate > 0 ? Mathf.RoundToInt(refreshRate) : null;
        }
    }

    private Vector2I FreeArea => UsableRect.Size - new Vector2I(0, TitleBarHeight);

    private int TitleBarHeight => Mathf.Max(0, _window.GetSizeWithDecorations().Y - _window.Size.Y);

    public void Setup(ClientSettings settings, Window window, bool isVsyncDisabledForRun, bool areFpsLimitsIgnored)
    {
        _settings = settings;
        _window = window;
        _isVsyncDisabledForRun = isVsyncDisabledForRun;
        _areFpsLimitsIgnored = areFpsLimitsIgnored;
    }

    public override void _EnterTree()
    {
        _settings.VsyncChanged += ApplyVsync;
        _settings.FpsLimitChanged += ApplyFpsLimit;
        _settings.BackgroundFpsLimitChanged += ApplyFpsLimit;
        _settings.DisplayChanged += ApplyFpsLimit;
    }

    public override void _Ready()
    {
        if (CanChangeWindow)
        {
            OpenAtSavedSize();

            _settings.DisplayChanged += MoveToDisplay;
            _settings.WindowSizeChanged += ApplyWindowSize;
        }

        if (!_isVsyncDisabledForRun)
        {
            ApplyVsync();
        }

        _isFocused = _window.HasFocus();

        ApplyFpsLimit();
    }

    public override void _ExitTree()
    {
        _settings.VsyncChanged -= ApplyVsync;
        _settings.FpsLimitChanged -= ApplyFpsLimit;
        _settings.BackgroundFpsLimitChanged -= ApplyFpsLimit;
        _settings.DisplayChanged -= ApplyFpsLimit;
        _settings.DisplayChanged -= MoveToDisplay;
        _settings.WindowSizeChanged -= ApplyWindowSize;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMPositionChanged)
        {
            SaveCurrentDisplay();

            return;
        }

        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)
        {
            _isFocused = what == NotificationApplicationFocusIn;

            ApplyFpsLimit();
        }
    }

    public void TryWindowMode(WindowMode mode)
    {
        if (ReplaceUnavailable(mode) == WindowMode)
        {
            return;
        }

        ChangeTriedWindowMode(ReplaceUnavailable(mode) == ReplaceUnavailable(_settings.WindowMode) ? null : mode);
    }

    public void KeepWindowMode()
    {
        if (_triedWindowMode is not { } tried)
        {
            return;
        }

        _triedWindowMode = null;
        _settings.ChangeWindowMode(tried);
    }

    public void RestoreWindowMode()
    {
        ChangeTriedWindowMode(null);
    }

    private void ChangeTriedWindowMode(WindowMode? mode)
    {
        var oldWindowMode = WindowMode;

        _triedWindowMode = mode;

        if (WindowMode == oldWindowMode)
        {
            return;
        }

        ApplyWindowMode();
        WindowModeChanged?.Invoke();
    }

    private WindowMode ReplaceUnavailable(WindowMode mode)
    {
        return mode == WindowMode.Borderless && !CanChooseBorderless ? WindowMode.Fullscreen : mode;
    }

    private void OpenAtSavedSize()
    {
        _window.Size = GetWindowSize();

        MoveToCenter();

        if (!IsWindowed)
        {
            EnterFullscreen();
        }
    }

    private void ApplyWindowMode()
    {
        if (!CanChangeWindow)
        {
            return;
        }

        if (!IsWindowed)
        {
            EnterFullscreen();

            return;
        }

        EnterWindowed();
    }

    private void EnterFullscreen()
    {
        _window.Mode = WindowMode == WindowMode.Fullscreen
            ? Window.ModeEnum.ExclusiveFullscreen
            : Window.ModeEnum.Fullscreen;
    }

    private void SaveCurrentDisplay()
    {
        var display = _window.CurrentScreen;

        if (!IsNodeReady() || !CanChooseDisplay || display == DisplayIndex || display < 0 || display >= DisplayCount)
        {
            return;
        }

        _settings.ChangeDisplay(display);
    }

    private void MoveToDisplay()
    {
        if (_window.CurrentScreen == DisplayIndex)
        {
            return;
        }

        if (!IsWindowed)
        {
            _window.CurrentScreen = DisplayIndex;

            return;
        }

        if (!WindowSizes.Contains(_window.Size))
        {
            _window.Size = FindDefaultWindowSize();
        }

        MoveToCenter();

        _settings.ChangeWindowSize(_window.Size);
    }

    private void ApplyWindowSize()
    {
        if (!IsWindowed || _window.Size == _settings.WindowSize)
        {
            return;
        }

        EnterWindowed();
    }

    private void EnterWindowed()
    {
        if (_window.Mode != Window.ModeEnum.Windowed)
        {
            _window.Mode = Window.ModeEnum.Windowed;
        }

        _window.Size = GetWindowSize();

        MoveToCenter();
    }

    private Vector2I GetWindowSize()
    {
        return _settings.WindowSize is { } size && WindowSizes.Contains(size) ? size : FindDefaultWindowSize();
    }

    private Vector2I FindDefaultWindowSize()
    {
        return WindowSizes.LastOrDefault(IsSixteenByNine, MinimumWindowSize);
    }

    private static bool IsSixteenByNine(Vector2I size)
    {
        return Mathf.Abs(size.X * 9 - size.Y * 16) <= size.Y / 10;
    }

    private void MoveToCenter()
    {
        var usableRect = UsableRect;
        var titleBar = new Vector2I(0, TitleBarHeight);

        _window.Position = usableRect.Position + (usableRect.Size - _window.Size - titleBar) / 2 + titleBar;
    }

    private void ApplyVsync()
    {
        DisplayServer.WindowSetVsyncMode(_settings.IsVsyncOn
            ? DisplayServer.VSyncMode.Enabled
            : DisplayServer.VSyncMode.Disabled);
    }

    private void ApplyFpsLimit()
    {
        if (_areFpsLimitsIgnored)
        {
            return;
        }

        Engine.MaxFps = GetMaxFps();
    }

    private int GetMaxFps()
    {
        var fpsLimit = FpsLimit;
        var backgroundFpsLimit = _settings.BackgroundFpsLimit;

        if (_isFocused || backgroundFpsLimit == BackgroundFpsLimit.Off)
        {
            return (int)fpsLimit;
        }

        return fpsLimit == FpsLimit.None
            ? (int)backgroundFpsLimit
            : Math.Min((int)fpsLimit, (int)backgroundFpsLimit);
    }
}
