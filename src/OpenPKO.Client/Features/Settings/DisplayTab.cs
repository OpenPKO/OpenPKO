using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Settings;

public partial class DisplayTab : SettingsTab
{
    private const string DisplayNumberKey = "settings.display.number";

    private const string WindowModeKey = "settings.window-mode";

    private const string KeepWindowModeKey = "settings.window-mode.keep-question";

    private const string KeepKey = "settings.window-mode.keep";

    private const string GoBackKey = "settings.window-mode.go-back";

    private const string NoFpsLimitKey = "settings.fps-limit.none";

    private const string BackgroundFpsLimitOffKey = "settings.background-fps-limit.off";

    private static readonly BackgroundFpsLimit[] BackgroundFpsLimits =
    [
        BackgroundFpsLimit.Off, BackgroundFpsLimit.Fps10, BackgroundFpsLimit.Fps30, BackgroundFpsLimit.Fps60
    ];

    private readonly List<WindowMode> _windowModes = [];

    private readonly List<Vector2I> _windowSizes = [];

    private readonly List<FpsLimit> _fpsLimits = [];

    private ClientSettings _settings = null!;

    private MainWindow _mainWindow = null!;

    private Localizer _localizer = null!;

    private Window _window = null!;

    [Export] public Control WindowModeRow { get; set; } = null!;

    [Export] public Dropdown WindowModeDropdown { get; set; } = null!;

    [Export] public ConfirmPopup WindowModePopup { get; set; } = null!;

    [Export] public Timer WindowModeTimer { get; set; } = null!;

    [Export] public Control DisplayRow { get; set; } = null!;

    [Export] public Dropdown DisplayDropdown { get; set; } = null!;

    [Export] public Control WindowSizeRow { get; set; } = null!;

    [Export] public Dropdown WindowSizeDropdown { get; set; } = null!;

    [Export] public CheckBox VsyncCheckBox { get; set; } = null!;

    [Export] public Dropdown FpsLimitDropdown { get; set; } = null!;

    [Export] public Dropdown BackgroundFpsLimitDropdown { get; set; } = null!;

    private int SecondsLeft => (int)Math.Ceiling(WindowModeTimer.TimeLeft);

    public void Setup(ClientSettings settings, MainWindow mainWindow, Localizer localizer)
    {
        _settings = settings;
        _mainWindow = mainWindow;
        _localizer = localizer;
    }

    public override void _EnterTree()
    {
        _window = GetWindow();
        _window.SizeChanged += UpdateWindowSizeDropdown;
        _mainWindow.WindowModeChanged += RefreshSettings;
        _settings.DisplayChanged += RefreshSettings;
        _settings.VsyncChanged += RefreshSettings;
        _settings.FpsLimitChanged += RefreshSettings;
        _settings.BackgroundFpsLimitChanged += RefreshSettings;
        _localizer.LanguageChanged += UpdateDropdowns;
    }

    public override void _ExitTree()
    {
        _window.SizeChanged -= UpdateWindowSizeDropdown;
        _mainWindow.WindowModeChanged -= RefreshSettings;
        _settings.DisplayChanged -= RefreshSettings;
        _settings.VsyncChanged -= RefreshSettings;
        _settings.FpsLimitChanged -= RefreshSettings;
        _settings.BackgroundFpsLimitChanged -= RefreshSettings;
        _localizer.LanguageChanged -= UpdateDropdowns;

        if (_mainWindow.IsTryingWindowMode)
        {
            RestoreWindowMode();
        }
    }

    public override void _Ready()
    {
        WindowModeDropdown.ItemSelected += index =>
        {
            _mainWindow.TryWindowMode(_windowModes[index]);
            OpenWindowModePopup();
        };
        WindowModePopup.Confirmed += KeepWindowMode;
        WindowModePopup.Closed += RestoreWindowMode;
        WindowModeTimer.Timeout += RestoreWindowMode;
        DisplayDropdown.ItemSelected += _settings.ChangeDisplay;
        WindowSizeDropdown.ItemSelected += index => _settings.ChangeWindowSize(_windowSizes[index]);
        VsyncCheckBox.Toggled += _settings.ChangeVsync;
        FpsLimitDropdown.ItemSelected += index => _settings.ChangeFpsLimit(_fpsLimits[index]);
        BackgroundFpsLimitDropdown.ItemSelected +=
            index => _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimits[index]);
        WindowModeRow.Visible = _mainWindow.CanChangeWindow;
        DisplayRow.Visible = _mainWindow.CanChooseDisplay;
        _windowModes.AddRange(Enum.GetValues<WindowMode>()
            .Where(mode => mode != WindowMode.Borderless || _mainWindow.CanChooseBorderless));
        SetProcess(false);

        UpdateDropdowns();
    }

    public override void _Process(double delta)
    {
        WindowModePopup.MessageLabel.Text = FormatKeepWindowModeQuestion();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetDisplay();
        _settings.ResetWindowSize();
        _settings.ResetVsync();
        _settings.ResetFpsLimit();
        _settings.ResetBackgroundFpsLimit();
        _mainWindow.TryWindowMode(ClientSettings.DefaultWindowMode);

        if (_mainWindow.CanChangeWindow)
        {
            OpenWindowModePopup();
        }
        else
        {
            _mainWindow.KeepWindowMode();
        }
    }

    public void RestoreWindowMode()
    {
        _mainWindow.RestoreWindowMode();

        CloseWindowModePopup();
    }

    private void OpenWindowModePopup()
    {
        if (!_mainWindow.IsTryingWindowMode)
        {
            CloseWindowModePopup();

            return;
        }

        WindowModeTimer.Start();
        SetProcess(true);
        WindowModePopup.Open(_localizer.Text(WindowModeKey), FormatKeepWindowModeQuestion(), _localizer.Text(KeepKey),
            isDestructive: false, _localizer.Text(GoBackKey));
    }

    private void KeepWindowMode()
    {
        _mainWindow.KeepWindowMode();

        CloseWindowModePopup();
    }

    private void CloseWindowModePopup()
    {
        SetProcess(false);
        WindowModeTimer.Stop();
        WindowModePopup.Hide();
    }

    private string FormatKeepWindowModeQuestion()
    {
        return _localizer.Text(KeepWindowModeKey, new Dictionary<string, object> { ["seconds"] = SecondsLeft });
    }

    private void UpdateDropdowns()
    {
        WindowModeDropdown.SetItems([.. _windowModes.Select(mode => _localizer.Text(GetTextKey(mode)))]);
        DisplayDropdown.SetItems([.. Enumerable.Range(1, _mainWindow.DisplayCount).Select(number =>
            _localizer.Text(DisplayNumberKey, new Dictionary<string, object> { ["number"] = number }))]);
        BackgroundFpsLimitDropdown.SetItems(
            [.. BackgroundFpsLimits.Select(limit => FormatFps((int)limit, BackgroundFpsLimitOffKey))]);

        RefreshSettings();
    }

    private void RefreshSettings()
    {
        WindowModeDropdown.Select(_windowModes.IndexOf(_mainWindow.WindowMode));
        WindowSizeRow.Visible = _mainWindow.CanChangeWindow && _mainWindow.IsWindowed;
        DisplayDropdown.Select(_mainWindow.DisplayIndex);
        VsyncCheckBox.SetPressedNoSignal(_settings.IsVsyncOn);
        BackgroundFpsLimitDropdown.Select(Array.IndexOf(BackgroundFpsLimits, _settings.BackgroundFpsLimit));

        UpdateFpsLimitDropdown();
        UpdateWindowSizeDropdown();
    }

    private void UpdateFpsLimitDropdown()
    {
        _fpsLimits.Clear();
        _fpsLimits.AddRange(_mainWindow.FpsLimits);

        FpsLimitDropdown.SetItems([.. _fpsLimits.Select(limit => FormatFps((int)limit, NoFpsLimitKey))]);
        FpsLimitDropdown.Select(_fpsLimits.IndexOf(_mainWindow.FpsLimit));
    }

    private void UpdateWindowSizeDropdown()
    {
        _windowSizes.Clear();
        _windowSizes.AddRange(_mainWindow.WindowSizes);

        WindowSizeDropdown.SetItems([.. _windowSizes.Select(size => $"{size.X} × {size.Y}")]);
        WindowSizeDropdown.Select(_windowSizes.IndexOf(_window.Size));
    }

    private string FormatFps(int fps, string zeroKey)
    {
        return fps == 0 ? _localizer.Text(zeroKey) : fps.ToString(CultureInfo.InvariantCulture);
    }

    private static string GetTextKey(WindowMode mode)
    {
        return mode switch
        {
            WindowMode.Windowed => "settings.window-mode.windowed",
            WindowMode.Borderless => "settings.window-mode.borderless",
            WindowMode.Fullscreen => "settings.window-mode.fullscreen",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
        };
    }
}
