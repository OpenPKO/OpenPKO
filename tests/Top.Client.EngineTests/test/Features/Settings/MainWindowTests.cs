using System.IO;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Settings;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Settings;

[TestSuite]
[RequireGodotRuntime]
public class MainWindowTests
{
    private SceneTree _tree = null!;

    private Vector2I _rootSize;

    private string _settingsPath = null!;

    private ClientSettings _settings = null!;

    private MainWindow _mainWindow = null!;

    [BeforeTest]
    public void CreateSettings()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _rootSize = _tree.Root.Size;
        _settingsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _settings = new ClientSettings(_settingsPath);
    }

    [AfterTest]
    public void RestoreEngine()
    {
        Engine.MaxFps = 0;
        _tree.Root.Size = _rootSize;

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

    private void AddMainWindow(bool areFpsLimitsIgnored = false)
    {
        _mainWindow = new MainWindow();

        _mainWindow.Setup(_settings, _tree.Root, isVsyncDisabledForRun: false,
            areFpsLimitsIgnored: areFpsLimitsIgnored);
        _tree.Root.AddChild(_mainWindow);
        AutoFree(_mainWindow);
    }

    private void SendFocus(long notification)
    {
        _tree.Root.PropagateNotification((int)notification);
    }
}
