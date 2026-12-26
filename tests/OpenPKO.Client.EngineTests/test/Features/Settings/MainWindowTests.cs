using System.IO;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Settings;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Settings;

[TestSuite]
[RequireGodotRuntime]
public class MainWindowTests
{
    private SceneTree _tree = null!;

    private Vector2I _rootSize;

    private float _rootScaleFactor;

    private string _settingsPath = null!;

    private ClientSettings _settings = null!;

    private MainWindow _mainWindow = null!;

    private FakeScreenScaleSource _screenScaleSource = null!;

    [BeforeTest]
    public void CreateSettings()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _rootSize = _tree.Root.Size;
        _rootScaleFactor = _tree.Root.ContentScaleFactor;
        _settingsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _settings = new ClientSettings(_settingsPath);
        _screenScaleSource = new FakeScreenScaleSource();
    }

    [AfterTest]
    public void RestoreEngine()
    {
        Engine.MaxFps = 0;
        _tree.Root.Size = _rootSize;
        _tree.Root.ContentScaleFactor = _rootScaleFactor;

        if (File.Exists(_settingsPath))
        {
            File.Delete(_settingsPath);
        }
    }

    [TestCase]
    public void The_saved_fps_limit_applies_at_start()
    {
        _settings.ChangeFpsLimit(FpsLimit.Fps144);

        AddMainWindow();

        AssertThat(Engine.MaxFps).IsEqual(144);
    }

    [TestCase]
    public void No_fps_limit_leaves_the_engine_unlimited()
    {
        Engine.MaxFps = 75;

        AddMainWindow();

        AssertThat(Engine.MaxFps).IsEqual(0);
    }

    [TestCase]
    public void A_focus_loss_sets_the_background_fps_limit_and_a_focus_return_sets_the_fps_limit_again()
    {
        _settings.ChangeFpsLimit(FpsLimit.Fps120);
        _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Fps10);
        AddMainWindow();

        SendFocus(Node.NotificationApplicationFocusOut);

        AssertThat(Engine.MaxFps).IsEqual(10);

        SendFocus(Node.NotificationApplicationFocusIn);

        AssertThat(Engine.MaxFps).IsEqual(120);
    }

    [TestCase]
    public void Same_as_the_fps_limit_keeps_the_fps_limit_when_not_in_focus()
    {
        _settings.ChangeFpsLimit(FpsLimit.Fps60);
        _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Off);
        AddMainWindow();

        SendFocus(Node.NotificationApplicationFocusOut);

        AssertThat(Engine.MaxFps).IsEqual(60);
    }

    [TestCase]
    public void A_change_applies_the_limit_of_the_current_focus_at_once()
    {
        AddMainWindow();

        _settings.ChangeFpsLimit(FpsLimit.Fps30);

        AssertThat(Engine.MaxFps).IsEqual(30);

        SendFocus(Node.NotificationApplicationFocusOut);
        _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Fps60);
        _settings.ChangeFpsLimit(FpsLimit.Fps144);

        AssertThat(Engine.MaxFps).IsEqual(60);

        SendFocus(Node.NotificationApplicationFocusIn);

        AssertThat(Engine.MaxFps).IsEqual(144);
    }

    [TestCase]
    public void The_fps_limit_when_not_in_focus_never_raises_the_fps_limit()
    {
        _settings.ChangeFpsLimit(FpsLimit.Fps30);
        _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Fps60);
        AddMainWindow();

        SendFocus(Node.NotificationApplicationFocusOut);

        AssertThat(Engine.MaxFps).IsEqual(30);

        _settings.ChangeFpsLimit(FpsLimit.None);

        AssertThat(Engine.MaxFps).IsEqual(60);
    }

    [TestCase]
    public void A_crowd_benchmark_run_ignores_the_saved_fps_limits()
    {
        _settings.ChangeFpsLimit(FpsLimit.Fps30);
        _settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Fps10);
        AddMainWindow(areFpsLimitsIgnored: true);

        AssertThat(Engine.MaxFps).IsEqual(0);

        SendFocus(Node.NotificationApplicationFocusOut);

        AssertThat(Engine.MaxFps).IsEqual(0);

        _settings.ChangeFpsLimit(FpsLimit.Fps60);

        AssertThat(Engine.MaxFps).IsEqual(0);
        AssertThat(new ClientSettings(_settingsPath).FpsLimit).IsEqual(FpsLimit.Fps60);
    }

    [TestCase]
    public void A_try_of_the_saved_window_mode_is_no_try()
    {
        AddMainWindow();
        _mainWindow.TryWindowMode(WindowMode.Borderless);

        _mainWindow.TryWindowMode(WindowMode.Windowed);

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(_mainWindow.IsTryingWindowMode).IsFalse();
    }

    [TestCase]
    public void At_start_the_saved_ui_scale_applies_as_the_largest_step_that_leaves_800_by_600_of_ui_space()
    {
        _settings.ChangeUiScale(UiScale.Percent300);
        _tree.Root.ContentScaleFactor = 1f;

        AddMainWindow();

        var uiSpace = _tree.Root.GetVisibleRect().Size;
        AssertThat(_tree.Root.ContentScaleMode).IsEqual(Window.ContentScaleModeEnum.Disabled);
        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(_mainWindow.UiScale.ToFactor(), 0.001f);
        AssertThat(_mainWindow.UiScale).IsNotEqual(UiScale.Percent300);
        AssertThat(uiSpace.X >= 799.5f && uiSpace.Y >= 599.5f).IsTrue();
    }

    [TestCase]
    public void A_saved_ui_scale_that_fits_applies_exactly()
    {
        _settings.ChangeUiScale(UiScale.Percent150);
        AddMainWindow();

        _tree.Root.Size = new Vector2I(3840, 2160);

        AssertThat(_tree.Root.ContentScaleMode).IsEqual(Window.ContentScaleModeEnum.Disabled);
        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.5f, 0.001f);
    }

    [TestCase]
    public void A_ui_scale_that_does_not_fit_applies_the_largest_step_that_fits_and_comes_back_when_the_window_grows()
    {
        _settings.ChangeUiScale(UiScale.Percent300);
        AddMainWindow();

        _tree.Root.Size = new Vector2I(1366, 768);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.25f, 0.001f);

        _tree.Root.Size = new Vector2I(5120, 2880);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(3f, 0.001f);
        AssertThat(new ClientSettings(_settingsPath).UiScale).IsEqual(UiScale.Percent300);
    }

    [TestCase]
    public void A_window_narrower_than_the_hud_keeps_100_percent()
    {
        AddMainWindow();

        _tree.Root.Size = new Vector2I(1366, 768);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1f, 0.001f);
    }

    [TestCase]
    public void A_changed_ui_scale_applies_at_once()
    {
        AddMainWindow();
        _tree.Root.Size = new Vector2I(1920, 1080);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1f, 0.001f);

        _settings.ChangeUiScale(UiScale.Percent75);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(0.75f, 0.001f);
    }

    [TestCase(1.5f, 1.5f)]
    [TestCase(1.3f, 1.25f)]
    [TestCase(1f, 1f)]
    [TestCase(0.5f, 0.75f)]
    public void Auto_applies_the_screen_scale_rounded_down_to_a_step_and_at_least_75_percent(float screenScale,
        float appliedScale)
    {
        _screenScaleSource.Scale = screenScale;
        AddMainWindow();

        _tree.Root.Size = new Vector2I(3840, 2160);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(appliedScale, 0.001f);
    }

    [TestCase]
    public void Auto_above_the_largest_step_that_fits_applies_the_largest_step_that_fits()
    {
        _screenScaleSource.Scale = 3f;
        AddMainWindow();

        _tree.Root.Size = new Vector2I(1366, 768);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.25f, 0.001f);
    }

    [TestCase]
    public void A_change_of_the_screen_scale_changes_the_applied_auto_scale()
    {
        AddMainWindow();
        _tree.Root.Size = new Vector2I(3840, 2160);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1f, 0.001f);

        _screenScaleSource.Scale = 1.5f;
        _tree.Root.PropagateNotification((int)Node.NotificationWMPositionChanged);

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.5f, 0.001f);
        AssertThat(new ClientSettings(_settingsPath).UiScale).IsEqual(UiScale.Auto);
    }

    private void AddMainWindow(bool areFpsLimitsIgnored = false)
    {
        _mainWindow = new MainWindow();

        _mainWindow.Setup(_settings, _tree.Root, isVsyncDisabledForRun: false,
            areFpsLimitsIgnored: areFpsLimitsIgnored, screenScaleSource: _screenScaleSource);
        _tree.Root.AddChild(_mainWindow);
        AutoFree(_mainWindow);
    }

    private void SendFocus(long notification)
    {
        _tree.Root.PropagateNotification((int)notification);
    }
}
