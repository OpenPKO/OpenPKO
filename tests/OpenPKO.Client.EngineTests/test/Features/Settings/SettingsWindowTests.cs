using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.EngineTests.Test.UI;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Settings;

[TestSuite]
[RequireGodotRuntime]
public class SettingsWindowTests
{
    private const string WindowPath = "res://Features/Settings/SettingsWindow.tscn";

    private const string PorcelainId = "top:porcelain";

    private const double WaitSecondsLimit = 5;

    private const double ConfirmationSecondsLimit = 20;

    private const int ProjectShadowAtlasSize = 8192;

    private static readonly GraphicsSettings DefaultGraphics =
        GraphicsSettings.GetDefault(RenderingServer.GetVideoAdapterType());

    private SceneTree _tree = null!;

    private Vector2I _rootSize;

    private float _rootScaleFactor;

    private string _settingsPath = null!;

    private ClientSettings _settings = null!;

    private MainWindow _mainWindow = null!;

    private FakeScreenScaleSource _screenScaleSource = null!;

    private ActiveTheme _activeTheme = null!;

    private Localizer _localizer = null!;

    private Vector2I _windowPosition;

    [BeforeTest]
    public void CreateSettings()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _rootSize = _tree.Root.Size;
        _rootScaleFactor = _tree.Root.ContentScaleFactor;
        _settingsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _screenScaleSource = new FakeScreenScaleSource();
        ReadSettings();
        _activeTheme = new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders);
        _activeTheme.Start(ThemeLibrary.NavyId);
        _localizer = new Localizer("en");
        _windowPosition = _tree.Root.Position;
    }

    [AfterTest]
    public void RestoreEngine()
    {
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        Engine.MaxFps = 0;
        _tree.Root.Size = _rootSize;
        _tree.Root.ContentScaleFactor = _rootScaleFactor;
    }

    [AfterTest]
    public void RestoreProjectGraphics()
    {
        var viewport = _tree.Root;
        viewport.Msaa3D = Viewport.Msaa.Msaa4X;
        viewport.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;
        viewport.UseTaa = false;
        viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
        viewport.Scaling3DScale = 1;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftUltra);
        RenderingServer.DirectionalShadowAtlasSetSize(ProjectShadowAtlasSize, true);
    }

    [AfterTest]
    public void RestoreWindow()
    {
        _tree.Root.Position = _windowPosition;
    }

    [TestCase]
    public void The_tabs_are_game_interface_display_graphics_and_audio_in_this_order()
    {
        var window = AddWindow();

        AssertThat(window.Tabs.GetChildren().OfType<Button>().Select(tab => tab.Text))
            .ContainsExactly("Game", "Interface", "Display", "Graphics", "Audio");
        AssertThat(window.Title).IsEqual("Settings");
    }

    [TestCase]
    public void A_tab_shows_its_own_page()
    {
        var window = AddWindow();

        AssertThat(window.GameTab.Visible).IsTrue();
        AssertThat(window.InterfaceTab.Visible).IsFalse();

        PressTab(window, "Interface");

        AssertThat(window.GameTab.Visible).IsFalse();
        AssertThat(window.InterfaceTab.Visible).IsTrue();

        PressTab(window, "Display");

        AssertThat(window.InterfaceTab.Visible).IsFalse();
        AssertThat(window.DisplayTab.Visible).IsTrue();

        PressTab(window, "Graphics");

        AssertThat(window.DisplayTab.Visible).IsFalse();
        AssertThat(window.GraphicsTab.Visible).IsTrue();
    }

    [TestCase]
    public void The_show_mounts_check_box_changes_the_setting_and_saves_it()
    {
        var window = AddWindow();

        AssertThat(window.GameTab.MountsCheckBox.ButtonPressed).IsTrue();

        window.GameTab.MountsCheckBox.ButtonPressed = false;

        AssertThat(_settings.AreMountsShown).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsFalse();

        window.GameTab.MountsCheckBox.ButtonPressed = true;

        AssertThat(_settings.AreMountsShown).IsTrue();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsTrue();
    }

    [TestCase]
    public async Task A_theme_choice_applies_the_theme_and_saves_it()
    {
        var window = AddWindow();
        var dropdown = window.InterfaceTab.ThemeDropdown;

        await WaitUntil(() => dropdown.ItemTexts().Length > 1);

        AssertThat(dropdown.ItemTexts()).Contains("Navy", "Porcelain");
        AssertThat(dropdown.Text).IsEqual("Navy");

        dropdown.Choose("Porcelain");
        await WaitUntil(() => _settings.ThemeId == PorcelainId);

        AssertThat(_activeTheme.Id).IsEqual(PorcelainId);
        AssertThat(dropdown.Text).IsEqual("Porcelain");
        AssertThat(new ClientSettings(_settingsPath).ThemeId).IsEqual(PorcelainId);
    }

    [TestCase]
    public void A_language_choice_applies_the_language_and_saves_it()
    {
        _settings.ChangeLanguage("fr");

        var window = AddWindow();
        var dropdown = window.InterfaceTab.LanguageDropdown;

        AssertThat(dropdown.ItemTexts()).Contains("English");

        dropdown.Choose("English");

        AssertThat(_localizer.LanguageId).IsEqual("en");
        AssertThat(dropdown.Text).IsEqual("English");
        AssertThat(new ClientSettings(_settingsPath).LanguageId).IsEqual("en");
    }

    [TestCase]
    public async Task A_change_from_outside_the_window_shows_in_the_window()
    {
        var window = AddWindow();
        var dropdown = window.InterfaceTab.ThemeDropdown;

        await WaitUntil(() => dropdown.ItemTexts().Length > 1);

        _settings.ChangeMountsShown(false);
        await _activeTheme.Select(PorcelainId);

        AssertThat(window.GameTab.MountsCheckBox.ButtonPressed).IsFalse();
        AssertThat(dropdown.Text).IsEqual("Porcelain");
    }

    [TestCase]
    public async Task Reset_to_defaults_on_the_game_tab_resets_only_the_game_tab()
    {
        var window = AddWindow();

        await WaitUntil(() => window.InterfaceTab.ThemeDropdown.ItemTexts().Length > 1);

        window.GameTab.MountsCheckBox.ButtonPressed = false;
        window.InterfaceTab.ThemeDropdown.Choose("Porcelain");
        await WaitUntil(() => _settings.ThemeId == PorcelainId);

        PressTab(window, "Game");
        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.GameTab.MountsCheckBox.ButtonPressed).IsTrue();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsTrue();
        AssertThat(_activeTheme.Id).IsEqual(PorcelainId);
        AssertThat(new ClientSettings(_settingsPath).ThemeId).IsEqual(PorcelainId);
    }

    [TestCase]
    public async Task Reset_to_defaults_on_the_interface_tab_resets_only_the_interface_tab()
    {
        _settings.ChangeLanguage("fr");

        var window = AddWindow();

        await WaitUntil(() => window.InterfaceTab.ThemeDropdown.ItemTexts().Length > 1);

        window.GameTab.MountsCheckBox.ButtonPressed = false;
        window.InterfaceTab.ThemeDropdown.Choose("Porcelain");
        window.InterfaceTab.UiScaleDropdown.Choose("75%");
        await WaitUntil(() => _settings.ThemeId == PorcelainId);

        PressTab(window, "Interface");
        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => _settings.ThemeId == ThemeLibrary.NavyId);

        AssertThat(_activeTheme.Id).IsEqual(ThemeLibrary.NavyId);
        AssertThat(window.InterfaceTab.ThemeDropdown.Text).IsEqual("Navy");
        AssertThat(new ClientSettings(_settingsPath).ThemeId).IsEqual(ThemeLibrary.NavyId);
        AssertThat(new ClientSettings(_settingsPath).LanguageId).IsEqual(OS.GetLocaleLanguage());
        AssertThat(window.InterfaceTab.UiScaleDropdown.Text).IsEqual("Auto (100%)");
        AssertThat(new ClientSettings(_settingsPath).UiScale).IsEqual(UiScale.Auto);
        AssertThat(window.GameTab.MountsCheckBox.ButtonPressed).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsFalse();
    }

    [TestCase]
    public void A_ui_scale_choice_applies_the_scale_to_the_window_and_saves_it()
    {
        AddMainWindow();
        _tree.Root.Size = new Vector2I(3840, 2160);
        var window = AddWindow();
        var dropdown = window.InterfaceTab.UiScaleDropdown;

        AssertThat(dropdown.ItemTexts()).ContainsExactly("Auto (100%)", "75%", "90%", "100%", "110%", "125%",
            "150%", "175%", "200%", "250%", "300%");
        AssertThat(dropdown.Text).IsEqual("Auto (100%)");

        dropdown.Choose("150%");

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.5f, 0.001f);
        AssertThat(dropdown.Text).IsEqual("150%");
        AssertThat(new ClientSettings(_settingsPath).UiScale).IsEqual(UiScale.Percent150);
    }

    [TestCase]
    public void An_auto_choice_applies_the_screen_scale_to_the_window_and_saves_auto()
    {
        _settings.ChangeUiScale(UiScale.Percent300);
        _screenScaleSource.Scale = 1.25f;
        AddMainWindow();
        _tree.Root.Size = new Vector2I(3840, 2160);
        var window = AddWindow();
        var dropdown = window.InterfaceTab.UiScaleDropdown;

        dropdown.Choose("Auto (125%)");

        AssertThat(_tree.Root.ContentScaleFactor).IsEqualApprox(1.25f, 0.001f);
        AssertThat(dropdown.Text).IsEqual("Auto (125%)");
        AssertThat(new ClientSettings(_settingsPath).UiScale).IsEqual(UiScale.Auto);
    }

    [TestCase]
    public void The_ui_scale_steps_that_leave_less_than_800_by_600_of_ui_space_are_greyed_out()
    {
        AddMainWindow();
        _tree.Root.Size = new Vector2I(1920, 1080);
        var window = AddWindow();
        var dropdown = window.InterfaceTab.UiScaleDropdown;

        AssertThat(dropdown.EnabledItemTexts()).ContainsExactly("Auto (100%)", "75%", "90%", "100%", "110%",
            "125%", "150%", "175%");

        _tree.Root.Size = new Vector2I(2560, 1440);

        AssertThat(dropdown.EnabledItemTexts()).ContainsExactly("Auto (100%)", "75%", "90%", "100%", "110%",
            "125%", "150%", "175%", "200%");
    }

    [TestCase]
    public void The_ui_scale_dropdown_shows_the_applied_step_when_the_saved_step_does_not_fit()
    {
        _settings.ChangeUiScale(UiScale.Percent300);
        AddMainWindow();
        _tree.Root.Size = new Vector2I(1366, 768);

        var window = AddWindow();

        AssertThat(window.InterfaceTab.UiScaleDropdown.Text).IsEqual("125%");
    }

    [TestCase]
    public async Task An_open_window_that_a_ui_scale_change_pushes_past_the_edge_moves_back_on_screen()
    {
        AddMainWindow();
        _tree.Root.Size = new Vector2I(1920, 1080);
        var window = AddWindow();
        window.PlaceAt(new Vector2(1900, 1000) - window.Size);

        _settings.ChangeUiScale(UiScale.Percent150);
        await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);

        var area = _tree.Root.GetVisibleRect();
        AssertThat(area.Encloses(window.GetGlobalRect())).IsTrue();
    }

    [TestCase("Off", AntiAliasing.Off, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Disabled, false)]
    [TestCase("FXAA", AntiAliasing.Fxaa, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Fxaa, false)]
    [TestCase("SMAA", AntiAliasing.Smaa, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Smaa, false)]
    [TestCase("TAA", AntiAliasing.Taa, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Disabled, true)]
    [TestCase("MSAA 2×", AntiAliasing.Msaa2X, Viewport.Msaa.Msaa2X, Viewport.ScreenSpaceAAEnum.Disabled, false)]
    [TestCase("MSAA 4×", AntiAliasing.Msaa4X, Viewport.Msaa.Msaa4X, Viewport.ScreenSpaceAAEnum.Disabled, false)]
    [TestCase("MSAA 8×", AntiAliasing.Msaa8X, Viewport.Msaa.Msaa8X, Viewport.ScreenSpaceAAEnum.Disabled, false)]
    public void An_anti_aliasing_choice_sets_the_anti_aliasing_of_the_viewport_and_saves_it(string text,
        AntiAliasing saved, Viewport.Msaa msaa, Viewport.ScreenSpaceAAEnum screenSpaceAntiAliasing, bool usesTaa)
    {
        _settings.ChangeAntiAliasing(saved == AntiAliasing.Off ? AntiAliasing.Msaa8X : AntiAliasing.Off);
        AddGraphics();
        var window = AddWindow();
        var dropdown = window.GraphicsTab.AntiAliasingDropdown;

        dropdown.Choose(text);

        var viewport = _tree.Root;
        AssertThat(viewport.Msaa3D).IsEqual(msaa);
        AssertThat(viewport.ScreenSpaceAA).IsEqual(screenSpaceAntiAliasing);
        AssertThat(viewport.UseTaa).IsEqual(usesTaa);
        AssertThat(dropdown.Text).IsEqual(text);
        AssertThat(new ClientSettings(_settingsPath).AntiAliasing).IsEqual(saved);
    }

    [TestCase]
    public void The_anti_aliasing_choices_are_off_fxaa_smaa_taa_and_msaa_2x_4x_and_8x()
    {
        var window = AddWindow();
        var dropdown = window.GraphicsTab.AntiAliasingDropdown;

        AssertThat(dropdown.ItemTexts())
            .ContainsExactly("Off", "FXAA", "SMAA", "TAA", "MSAA 2×", "MSAA 4×", "MSAA 8×");
    }

    [TestCase]
    public void A_render_scale_below_100_percent_scales_the_3d_of_the_viewport_with_fsr_1()
    {
        AddGraphics();
        var window = AddWindow();
        var dropdown = window.GraphicsTab.RenderScaleDropdown;

        dropdown.Choose("75%");

        var viewport = _tree.Root;
        AssertThat(viewport.Scaling3DMode).IsEqual(Viewport.Scaling3DModeEnum.Fsr);
        AssertThat(Mathf.IsEqualApprox(viewport.Scaling3DScale, 0.75f)).IsTrue();
        AssertThat(dropdown.Text).IsEqual("75%");
        AssertThat(new ClientSettings(_settingsPath).RenderScale).IsEqual(75);
    }

    [TestCase]
    public void A_render_scale_of_100_percent_does_not_scale_the_3d_of_the_viewport()
    {
        _settings.ChangeRenderScale(50);
        AddGraphics();
        var window = AddWindow();

        window.GraphicsTab.RenderScaleDropdown.Choose("100%");

        var viewport = _tree.Root;
        AssertThat(viewport.Scaling3DMode).IsEqual(Viewport.Scaling3DModeEnum.Bilinear);
        AssertThat(viewport.Scaling3DScale).IsEqual(1f);
        AssertThat(new ClientSettings(_settingsPath).RenderScale).IsEqual(100);
    }

    [TestCase]
    public void The_render_scale_choices_go_from_50_to_100_percent_in_5_percent_steps_with_100_percent_at_first()
    {
        var window = AddWindow();
        var dropdown = window.GraphicsTab.RenderScaleDropdown;

        AssertThat(dropdown.ItemTexts()).ContainsExactly("50%", "55%", "60%", "65%", "70%", "75%", "80%", "85%",
            "90%", "95%", "100%");
        AssertThat(dropdown.Text).IsEqual("100%");
    }

    [TestCase]
    public void The_saved_graphics_settings_apply_to_the_viewport_at_start()
    {
        _settings.ChangeAntiAliasing(AntiAliasing.Smaa);
        _settings.ChangeRenderScale(60);

        AddGraphics();

        var viewport = _tree.Root;
        AssertThat(viewport.Msaa3D).IsEqual(Viewport.Msaa.Disabled);
        AssertThat(viewport.ScreenSpaceAA).IsEqual(Viewport.ScreenSpaceAAEnum.Smaa);
        AssertThat(viewport.UseTaa).IsFalse();
        AssertThat(viewport.Scaling3DMode).IsEqual(Viewport.Scaling3DModeEnum.Fsr);
        AssertThat(Mathf.IsEqualApprox(viewport.Scaling3DScale, 0.6f)).IsTrue();
    }

    [TestCase]
    public void Reset_to_defaults_on_the_graphics_tab_resets_only_the_graphics_tab()
    {
        AddGraphics();
        var window = AddWindow();

        window.GameTab.MountsCheckBox.ButtonPressed = false;
        PressTab(window, "Graphics");
        window.GraphicsTab.AntiAliasingDropdown.Choose("TAA");
        window.GraphicsTab.RenderScaleDropdown.Choose("50%");

        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var viewport = _tree.Root;
        AssertThat(viewport.UseTaa).IsFalse();
        AssertThat(viewport.Scaling3DMode).IsEqual(Viewport.Scaling3DModeEnum.Bilinear);
        AssertThat(viewport.Scaling3DScale).IsEqual(1f);
        AssertThat(window.GraphicsTab.RenderScaleDropdown.Text).IsEqual("100%");
        var restarted = new ClientSettings(_settingsPath);
        AssertThat(restarted.AntiAliasing).IsEqual(DefaultGraphics.AntiAliasing);
        AssertThat(restarted.RenderScale).IsEqual(100);
        AssertThat(restarted.AreMountsShown).IsFalse();
    }

    [TestCase]
    public void The_shadow_quality_dropdown_shows_the_saved_level_and_lists_every_level()
    {
        _settings.ChangeShadowQuality(ShadowQuality.Medium);

        var window = AddWindow();
        var dropdown = window.GraphicsTab.ShadowQualityDropdown;

        AssertThat(dropdown.ItemTexts()).ContainsExactly("Off", "Low", "Medium", "High");
        AssertThat(dropdown.Text).IsEqual("Medium");
    }

    [TestCase]
    public void Reset_to_defaults_on_the_graphics_tab_resets_the_shadow_quality_and_only_the_graphics_tab()
    {
        var window = AddWindow();

        window.GameTab.MountsCheckBox.ButtonPressed = false;
        PressTab(window, "Graphics");
        window.GraphicsTab.ShadowQualityDropdown.Choose("Low");

        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(ShadowQuality.Low);

        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(DefaultGraphics.ShadowQuality);
        AssertThat(window.GameTab.MountsCheckBox.ButtonPressed).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsFalse();
    }

    [TestCase]
    public void The_preset_choices_are_low_medium_and_high_with_the_preset_of_the_saved_settings_at_first()
    {
        GraphicsSettings.ChangePreset(_settings, GraphicsPreset.Low);

        var window = AddWindow();
        var dropdown = window.GraphicsTab.PresetDropdown;

        AssertThat(dropdown.ItemTexts()).ContainsExactly("Low", "Medium", "High");
        AssertThat(dropdown.Text).IsEqual("Low");
    }

    [TestCase("Low", GraphicsPreset.Low, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Fxaa,
        Viewport.Scaling3DModeEnum.Fsr, 0.75f, "FXAA", "75%", "Low")]
    [TestCase("Medium", GraphicsPreset.Medium, Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Smaa,
        Viewport.Scaling3DModeEnum.Bilinear, 1f, "SMAA", "100%", "Medium")]
    [TestCase("High", GraphicsPreset.High, Viewport.Msaa.Msaa4X, Viewport.ScreenSpaceAAEnum.Disabled,
        Viewport.Scaling3DModeEnum.Bilinear, 1f, "MSAA 4×", "100%", "High")]
    public void A_preset_choice_sets_its_three_settings_and_the_viewport_and_saves_them(string text,
        GraphicsPreset preset, Viewport.Msaa msaa, Viewport.ScreenSpaceAAEnum screenSpaceAntiAliasing,
        Viewport.Scaling3DModeEnum scalingMode, float scale, string antiAliasingText, string renderScaleText,
        string shadowQualityText)
    {
        _settings.ChangeAntiAliasing(AntiAliasing.Taa);
        _settings.ChangeRenderScale(50);
        _settings.ChangeShadowQuality(ShadowQuality.Off);
        AddGraphics();
        var window = AddWindow();
        var tab = window.GraphicsTab;

        tab.PresetDropdown.Choose(text);

        var viewport = _tree.Root;
        AssertThat(viewport.Msaa3D).IsEqual(msaa);
        AssertThat(viewport.ScreenSpaceAA).IsEqual(screenSpaceAntiAliasing);
        AssertThat(viewport.UseTaa).IsFalse();
        AssertThat(viewport.Scaling3DMode).IsEqual(scalingMode);
        AssertThat(Mathf.IsEqualApprox(viewport.Scaling3DScale, scale)).IsTrue();
        AssertThat(tab.PresetDropdown.Text).IsEqual(text);
        AssertThat(tab.AntiAliasingDropdown.Text).IsEqual(antiAliasingText);
        AssertThat(tab.RenderScaleDropdown.Text).IsEqual(renderScaleText);
        AssertThat(tab.ShadowQualityDropdown.Text).IsEqual(shadowQualityText);
        AssertThat(GraphicsSettings.FindPreset(new ClientSettings(_settingsPath))).IsEqual(preset);
    }

    [TestCase]
    public void A_preset_choice_does_not_change_the_display_tab()
    {
        _settings.ChangeVsync(false);
        _settings.ChangeFpsLimit(FpsLimit.Fps60);
        var window = AddWindow();

        window.GraphicsTab.PresetDropdown.Choose("Low");

        var restarted = new ClientSettings(_settingsPath);
        AssertThat(restarted.IsVsyncOn).IsFalse();
        AssertThat(restarted.FpsLimit).IsEqual(FpsLimit.Fps60);
    }

    [TestCase]
    public void A_change_of_one_graphics_setting_by_hand_shows_custom_and_a_change_that_matches_a_preset_shows_it()
    {
        GraphicsSettings.ChangePreset(_settings, GraphicsPreset.High);

        var window = AddWindow();
        var tab = window.GraphicsTab;

        AssertThat(tab.PresetDropdown.Text).IsEqual("High");

        tab.AntiAliasingDropdown.Choose("SMAA");

        AssertThat(tab.PresetDropdown.Text).IsEqual("Custom");
        AssertThat(tab.PresetDropdown.ItemTexts()).ContainsExactly("Low", "Medium", "High");

        tab.ShadowQualityDropdown.Choose("Medium");

        AssertThat(tab.PresetDropdown.Text).IsEqual("Medium");
    }

    [TestCase]
    public void The_v_sync_check_box_changes_the_setting_and_saves_it()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");

        AssertThat(window.DisplayTab.VsyncCheckBox.ButtonPressed).IsTrue();

        window.DisplayTab.VsyncCheckBox.ButtonPressed = false;

        AssertThat(_settings.IsVsyncOn).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).IsVsyncOn).IsFalse();

        window.DisplayTab.VsyncCheckBox.ButtonPressed = true;

        AssertThat(_settings.IsVsyncOn).IsTrue();
        AssertThat(new ClientSettings(_settingsPath).IsVsyncOn).IsTrue();
    }

    [TestCase]
    public void The_fps_limit_choice_sets_the_engine_fps_limit_and_saves_it()
    {
        AddMainWindow();
        var window = AddWindow();
        var dropdown = window.DisplayTab.FpsLimitDropdown;
        PressTab(window, "Display");

        AssertThat(dropdown.ItemTexts()).ContainsExactly("30", "60", "90", "120", "144", "165", "240", "No limit");
        AssertThat(dropdown.Text).IsEqual("No limit");
        AssertThat(Engine.MaxFps).IsEqual(0);

        dropdown.Choose("60");

        AssertThat(Engine.MaxFps).IsEqual(60);
        AssertThat(dropdown.Text).IsEqual("60");
        AssertThat(new ClientSettings(_settingsPath).FpsLimit).IsEqual(FpsLimit.Fps60);

        dropdown.Choose("No limit");

        AssertThat(Engine.MaxFps).IsEqual(0);
    }

    [TestCase]
    public void The_background_fps_limit_choice_applies_on_a_focus_loss_and_saves_it()
    {
        AddMainWindow();
        var window = AddWindow();
        var dropdown = window.DisplayTab.BackgroundFpsLimitDropdown;
        PressTab(window, "Display");

        AssertThat(dropdown.ItemTexts()).ContainsExactly("Off", "10", "30", "60");
        AssertThat(dropdown.Text).IsEqual("30");

        window.DisplayTab.FpsLimitDropdown.Choose("144");
        dropdown.Choose("10");
        _tree.Root.PropagateNotification((int)Node.NotificationApplicationFocusOut);

        AssertThat(Engine.MaxFps).IsEqual(10);
        AssertThat(new ClientSettings(_settingsPath).BackgroundFpsLimit)
            .IsEqual(BackgroundFpsLimit.Fps10);

        _tree.Root.PropagateNotification((int)Node.NotificationApplicationFocusIn);

        AssertThat(Engine.MaxFps).IsEqual(144);
    }

    [TestCase]
    public void Reset_to_defaults_on_the_display_tab_resets_v_sync_and_the_fps_limits_only()
    {
        AddMainWindow();
        var window = AddWindow();

        window.GameTab.MountsCheckBox.ButtonPressed = false;
        PressTab(window, "Display");
        window.DisplayTab.VsyncCheckBox.ButtonPressed = false;
        window.DisplayTab.FpsLimitDropdown.Choose("30");
        window.DisplayTab.BackgroundFpsLimitDropdown.Choose("60");

        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var restarted = new ClientSettings(_settingsPath);
        AssertThat(window.DisplayTab.VsyncCheckBox.ButtonPressed).IsTrue();
        AssertThat(window.DisplayTab.FpsLimitDropdown.Text).IsEqual("No limit");
        AssertThat(window.DisplayTab.BackgroundFpsLimitDropdown.Text).IsEqual("30");
        AssertThat(Engine.MaxFps).IsEqual(0);
        AssertThat(restarted.IsVsyncOn).IsTrue();
        AssertThat(restarted.FpsLimit).IsEqual(FpsLimit.None);
        AssertThat(restarted.BackgroundFpsLimit).IsEqual(BackgroundFpsLimit.Fps30);
        AssertThat(restarted.AreMountsShown).IsFalse();
    }

    [TestCase]
    public void The_volume_sliders_change_the_volumes_and_save_them()
    {
        var window = AddWindow();

        window.AudioTab.MusicVolumeSlider.Value = 8;
        window.AudioTab.SoundVolumeSlider.Value = 0;

        var restarted = new ClientSettings(_settingsPath);
        AssertThat(_settings.MusicVolume).IsEqual(8);
        AssertThat(_settings.SoundVolume).IsEqual(0);
        AssertThat(restarted.MusicVolume).IsEqual(8);
        AssertThat(restarted.SoundVolume).IsEqual(0);
    }

    [TestCase]
    public void The_background_audio_check_box_changes_the_setting_and_saves_it()
    {
        var window = AddWindow();

        AssertThat(window.AudioTab.BackgroundAudioCheckBox.ButtonPressed).IsTrue();

        window.AudioTab.BackgroundAudioCheckBox.ButtonPressed = false;

        AssertThat(_settings.IsBackgroundAudioOn).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).IsBackgroundAudioOn).IsFalse();
    }

    [TestCase]
    public void Reset_to_defaults_on_the_audio_tab_resets_both_volumes_and_the_background_audio()
    {
        _settings.ChangeMusicVolume(0);
        _settings.ChangeSoundVolume(3);
        _settings.ChangeBackgroundAudio(false);

        var window = AddWindow();

        PressTab(window, "Audio");
        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var restarted = new ClientSettings(_settingsPath);
        AssertThat(window.AudioTab.MusicVolumeSlider.Value).IsEqual(5);
        AssertThat(window.AudioTab.SoundVolumeSlider.Value).IsEqual(10);
        AssertThat(restarted.MusicVolume).IsEqual(5);
        AssertThat(restarted.SoundVolume).IsEqual(10);
        AssertThat(window.AudioTab.BackgroundAudioCheckBox.ButtonPressed).IsTrue();
        AssertThat(restarted.IsBackgroundAudioOn).IsTrue();
    }

    [TestCase]
    public void The_display_setting_is_hidden_with_one_display()
    {
        AddMainWindow();
        var window = AddWindow();

        AssertThat(window.DisplayTab.DisplayRow.Visible).IsFalse();
    }

    [TestCase]
    public void The_window_mode_choices_are_windowed_borderless_and_fullscreen_with_windowed_at_first()
    {
        AddMainWindow();
        var window = AddWindow();
        var dropdown = window.DisplayTab.WindowModeDropdown;

        AssertThat(dropdown.ItemTexts()).ContainsExactly("Windowed", "Borderless", "Fullscreen");
        AssertThat(dropdown.Text).IsEqual("Windowed");
        AssertThat(window.DisplayTab.WindowModePopup.Visible).IsFalse();
    }

    [TestCase]
    public void A_window_mode_change_applies_at_once_and_asks_in_a_popup_to_keep_it_with_a_15_second_count()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Borderless");

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Borderless);
        AssertThat(window.DisplayTab.WindowModeDropdown.Text).IsEqual("Borderless");
        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.IsEmbedded()).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Keep this window mode? It goes back in 15 s.");
        AssertThat(popup.ConfirmButton.Text).IsEqual("Keep");
        AssertThat(popup.CancelButton.Text).IsEqual("Go back");
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase(Timeout = 30000)]
    public async Task A_window_mode_change_with_no_answer_goes_back_after_15_seconds_and_the_old_mode_stays_saved()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Fullscreen");
        var started = Stopwatch.GetTimestamp();

        await WaitUntil(() => popup.MessageLabel.Text == "Keep this window mode? It goes back in 14 s.");

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Fullscreen);

        await WaitUntil(() => _mainWindow.WindowMode == WindowMode.Windowed, ConfirmationSecondsLimit);

        AssertThat(Stopwatch.GetElapsedTime(started).TotalSeconds).IsGreaterEqual(14.5);
        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(window.DisplayTab.WindowModeDropdown.Text).IsEqual("Windowed");
        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsTrue();
        AssertThat(popup.Visible).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void A_kept_window_mode_is_saved()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Borderless");
        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Borderless);
        AssertThat(popup.Visible).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Borderless);
    }

    [TestCase]
    public void Go_back_restores_the_old_window_mode_at_once()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Fullscreen");
        popup.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(window.DisplayTab.WindowModeDropdown.Text).IsEqual("Windowed");
        AssertThat(popup.Visible).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void Escape_restores_the_old_window_mode_and_leaves_the_settings_window_open()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Fullscreen");
        _tree.Root.PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(window.DisplayTab.WindowModeDropdown.Text).IsEqual("Windowed");
        AssertThat(popup.Visible).IsFalse();
        AssertThat(window.Visible).IsTrue();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void The_window_size_row_is_hidden_in_fullscreen_and_shows_again_in_windowed()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var dropdown = window.DisplayTab.WindowModeDropdown;
        var popup = window.DisplayTab.WindowModePopup;

        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsTrue();

        dropdown.Choose("Borderless");

        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsFalse();

        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        dropdown.Choose("Fullscreen");

        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsFalse();

        dropdown.Choose("Windowed");

        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsTrue();
    }

    [TestCase]
    public void A_saved_fullscreen_mode_hides_the_window_size_row_when_the_window_opens()
    {
        _settings.ChangeWindowMode(WindowMode.Fullscreen);
        AddMainWindow();
        var window = AddWindow();

        AssertThat(window.DisplayTab.WindowModeDropdown.Text).IsEqual("Fullscreen");
        AssertThat(window.DisplayTab.WindowSizeRow.Visible).IsFalse();
    }

    [TestCase]
    public void Reset_to_defaults_on_the_display_tab_tries_windowed_with_the_popup()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;
        window.DisplayTab.WindowModeDropdown.Choose("Borderless");
        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        window.ResetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(popup.Visible).IsTrue();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Borderless);

        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void Closing_the_settings_window_during_the_count_goes_back_to_the_old_mode()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");
        var popup = window.DisplayTab.WindowModePopup;

        window.DisplayTab.WindowModeDropdown.Choose("Borderless");
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.Visible).IsFalse();
        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(popup.Visible).IsFalse();
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void A_settings_window_that_closes_for_good_during_the_count_goes_back_to_the_old_mode()
    {
        AddMainWindow();
        var window = AddWindow();
        PressTab(window, "Display");

        window.DisplayTab.WindowModeDropdown.Choose("Borderless");
        _tree.Root.RemoveChild(window);

        AssertThat(_mainWindow.WindowMode).IsEqual(WindowMode.Windowed);
        AssertThat(new ClientSettings(_settingsPath).WindowMode).IsEqual(WindowMode.Windowed);
    }

    [TestCase]
    public void Cancel_closes_the_window()
    {
        var window = AddWindow();

        window.GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });

        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public void Cancel_with_an_open_dropdown_closes_only_the_dropdown()
    {
        var window = AddWindow();

        PressTab(window, "Interface");
        window.InterfaceTab.LanguageDropdown.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.InterfaceTab.LanguageDropdown.Menu.Visible).IsTrue();

        window.GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });

        AssertThat(window.InterfaceTab.LanguageDropdown.Menu.Visible).IsFalse();
        AssertThat(window.Visible).IsTrue();
    }

    [TestCase]
    public void The_close_button_closes_the_window()
    {
        var window = AddWindow();

        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.Visible).IsFalse();
    }

    private SettingsWindow AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<SettingsWindow>();

        window.Setup(_settings, _mainWindow, _activeTheme, _localizer);
        _tree.Root.AddChild(window);
        _localizer.BindTree(window);
        window.Show();

        return AutoFree(window)!;
    }

    private void AddGraphics()
    {
        var graphics = new Graphics();

        graphics.Setup(_settings);
        _tree.Root.AddChild(graphics);
        AutoFree(graphics);
    }

    private void AddMainWindow()
    {
        _tree.Root.AddChild(_mainWindow);
    }

    private void ReadSettings()
    {
        _settings = new ClientSettings(_settingsPath);
        _mainWindow = AutoFree(new MainWindow())!;
        _mainWindow.Setup(_settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false,
            screenScaleSource: _screenScaleSource);
    }

    private static void PressTab(SettingsWindow window, string text)
    {
        var tab = window.Tabs.GetChildren().OfType<Button>().Single(button => button.Text == text);

        tab.ButtonPressed = true;
        tab.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private async Task WaitUntil(Func<bool> isDone, double secondsLimit = WaitSecondsLimit)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(secondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
