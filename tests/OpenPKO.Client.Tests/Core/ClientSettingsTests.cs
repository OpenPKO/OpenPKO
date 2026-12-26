using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Tests.Core
{
    public class ClientSettingsTests
    {
        private const string ChosenTheme = "test:chosen";

        private const string FirstServer = "127.0.0.1:1973";

        private const string SecondServer = "10.0.0.2:1973";

        private const string OldSettingsJson = $$"""{ "ThemeId": "{{ChosenTheme}}", "AreMountsShown": false }""";

        private static readonly SettingChange[] EverySetting =
        [
            new SettingChange("Theme", settings => settings.ChangeTheme(ChosenTheme),
                settings => settings.ThemeId == ChosenTheme),
            new SettingChange("Language", settings => settings.ChangeLanguage("test-language"),
                settings => settings.LanguageId == "test-language"),
            new SettingChange("Show mounts", settings => settings.ChangeMountsShown(false),
                settings => !settings.AreMountsShown),
            new SettingChange("Background audio", settings => settings.ChangeBackgroundAudio(false),
                settings => !settings.IsBackgroundAudioOn),
            new SettingChange("Map layers", settings => settings.RemoveMapLayer(MapLayer.FarNpcs),
                settings => !settings.MapLayers.Contains(MapLayer.FarNpcs)),
            new SettingChange("Filtered items", settings => settings.AddFilteredItem(1001),
                settings => settings.FilteredItemIds.Contains(1001)),
            new SettingChange("Quest auto-pin servers", settings => settings.ChangeQuestAutoPin(FirstServer, false),
                settings => !settings.IsQuestAutoPinOn(FirstServer)),
            new SettingChange("Pinned quests", settings => settings.ChangePinnedQuestIds(FirstServer, "Hero", [726]),
                settings => settings.FindPinnedQuestIds(FirstServer, "Hero").SequenceEqual([726])),
            new SettingChange("Chat panel size", settings => settings.ChangeChatPanelSize(new Godot.Vector2I(420, 260)),
                settings => settings.ChatPanelSize == new Godot.Vector2I(420, 260)),
            new SettingChange("Window size", settings => settings.ChangeWindowSize(new Godot.Vector2I(1366, 768)),
                settings => settings.WindowSize == new Godot.Vector2I(1366, 768)),
            new SettingChange("Anti-aliasing", settings => settings.ChangeAntiAliasing(AntiAliasing.Smaa),
                settings => settings.AntiAliasing == AntiAliasing.Smaa),
            new SettingChange("Render scale", settings => settings.ChangeRenderScale(75),
                settings => settings.RenderScale == 75),
            new SettingChange("Shadow quality", settings => settings.ChangeShadowQuality(ShadowQuality.Low),
                settings => settings.ShadowQuality == ShadowQuality.Low),
            new SettingChange("V-sync", settings => settings.ChangeVsync(false), settings => !settings.IsVsyncOn),
            new SettingChange("FPS limit", settings => settings.ChangeFpsLimit(FpsLimit.Fps60),
                settings => settings.FpsLimit == FpsLimit.Fps60),
            new SettingChange("Background FPS limit",
                settings => settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Fps10),
                settings => settings.BackgroundFpsLimit == BackgroundFpsLimit.Fps10),
            new SettingChange("Display", settings => settings.ChangeDisplay(0), settings => settings.DisplayIndex == 0),
            new SettingChange("Window mode", settings => settings.ChangeWindowMode(WindowMode.Borderless),
                settings => settings.WindowMode == WindowMode.Borderless),
            new SettingChange("UI scale", settings => settings.ChangeUiScale(UiScale.Percent150),
                settings => settings.UiScale == UiScale.Percent150)
        ];

        private static readonly SettingReset[] EveryResetSetting =
        [
            new SettingReset("Theme", settings => settings.ChangeTheme(ChosenTheme),
                settings => settings.ResetTheme(), settings => settings.ThemeId == ThemeLibrary.NavyId),
            new SettingReset("Show mounts", settings => settings.ChangeMountsShown(false),
                settings => settings.ResetMountsShown(), settings => settings.AreMountsShown),
            new SettingReset("Music volume", settings => settings.ChangeMusicVolume(0),
                settings => settings.ResetMusicVolume(), settings => settings.MusicVolume == 5),
            new SettingReset("Sound volume", settings => settings.ChangeSoundVolume(0),
                settings => settings.ResetSoundVolume(), settings => settings.SoundVolume == 10),
            new SettingReset("Background audio", settings => settings.ChangeBackgroundAudio(false),
                settings => settings.ResetBackgroundAudio(), settings => settings.IsBackgroundAudioOn),
            new SettingReset("V-sync", settings => settings.ChangeVsync(false),
                settings => settings.ResetVsync(), settings => settings.IsVsyncOn),
            new SettingReset("FPS limit", settings => settings.ChangeFpsLimit(FpsLimit.Fps144),
                settings => settings.ResetFpsLimit(), settings => settings.FpsLimit == FpsLimit.None),
            new SettingReset("Background FPS limit",
                settings => settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Off),
                settings => settings.ResetBackgroundFpsLimit(),
                settings => settings.BackgroundFpsLimit == BackgroundFpsLimit.Fps30),
            new SettingReset("Display", settings => settings.ChangeDisplay(0),
                settings => settings.ResetDisplay(), settings => settings.DisplayIndex == null),
            new SettingReset("Window size", settings => settings.ChangeWindowSize(new Godot.Vector2I(1366, 768)),
                settings => settings.ResetWindowSize(), settings => settings.WindowSize == null),
            new SettingReset("Window mode", settings => settings.ChangeWindowMode(WindowMode.Fullscreen),
                settings => settings.ChangeWindowMode(ClientSettings.DefaultWindowMode),
                settings => settings.WindowMode == WindowMode.Windowed),
            new SettingReset("UI scale", settings => settings.ChangeUiScale(UiScale.Percent200),
                settings => settings.ResetUiScale(), settings => settings.UiScale == UiScale.Auto)
        ];

        private string _path;

        [SetUp]
        public void CreateTempPath()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        }

        [TearDown]
        public void RemoveTempFile()
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }

        [Test]
        public void With_no_saved_settings_the_theme_is_navy()
        {
            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ThemeLibrary.NavyId));
        }

        [Test]
        public void A_changed_theme_is_read_again_after_a_restart()
        {
            new ClientSettings(_path).ChangeTheme(ChosenTheme);

            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ChosenTheme));
        }

        [Test]
        public void Map_layers_are_read_again_after_a_restart()
        {
            Assert.That(new ClientSettings(_path).MapLayers, Is.EquivalentTo(Enum.GetValues<MapLayer>()));

            var settings = new ClientSettings(_path);
            settings.RemoveMapLayer(MapLayer.FarNpcs);
            settings.RemoveMapLayer(MapLayer.MonsterAreas);
            settings.AddMapLayer(MapLayer.FarNpcs);

            Assert.That(new ClientSettings(_path).MapLayers,
                Is.EquivalentTo(new[] { MapLayer.AreaNames, MapLayer.FarNpcs }));
        }

        [Test]
        public void Mounts_show_by_default_and_a_hidden_mounts_setting_is_read_again_after_a_restart()
        {
            Assert.That(new ClientSettings(_path).AreMountsShown, Is.True);

            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.MountsShownChanged += () => changes++;
            settings.ChangeMountsShown(false);
            settings.ChangeMountsShown(false);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(new ClientSettings(_path).AreMountsShown, Is.False);
        }

        [Test]
        public void With_no_saved_settings_the_window_has_no_saved_size()
        {
            Assert.That(new ClientSettings(_path).WindowSize, Is.Null);
        }

        [Test]
        public void The_window_size_is_read_again_after_a_restart()
        {
            new ClientSettings(_path).ChangeWindowSize(new Godot.Vector2I(1280, 800));

            Assert.That(new ClientSettings(_path).WindowSize, Is.EqualTo(new Godot.Vector2I(1280, 800)));
        }

        [Test]
        public void The_anti_aliasing_and_the_render_scale_are_read_again_after_a_restart()
        {
            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.AntiAliasingChanged += () => changes++;
            settings.RenderScaleChanged += () => changes++;
            settings.ChangeAntiAliasing(AntiAliasing.Fxaa);
            settings.ChangeRenderScale(65);

            var restarted = new ClientSettings(_path);
            Assert.That(restarted.AntiAliasing, Is.EqualTo(AntiAliasing.Fxaa));
            Assert.That(restarted.RenderScale, Is.EqualTo(65));
            Assert.That(changes, Is.EqualTo(2));
        }

        [TestCase(ShadowQuality.Off)]
        [TestCase(ShadowQuality.Low)]
        [TestCase(ShadowQuality.Medium)]
        public void A_changed_shadow_quality_is_read_again_after_a_restart_and_tells_once(ShadowQuality quality)
        {
            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.ShadowQualityChanged += () => changes++;
            settings.ChangeShadowQuality(quality);
            settings.ChangeShadowQuality(quality);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(new ClientSettings(_path).ShadowQuality, Is.EqualTo(quality));
        }

        [Test]
        public void With_no_saved_settings_v_sync_is_on_with_no_fps_limit_and_30_fps_when_not_in_focus()
        {
            var settings = new ClientSettings(_path);

            Assert.That(settings.IsVsyncOn, Is.True);
            Assert.That(settings.FpsLimit, Is.EqualTo(FpsLimit.None));
            Assert.That(settings.BackgroundFpsLimit, Is.EqualTo(BackgroundFpsLimit.Fps30));
        }

        [Test]
        public void An_old_file_with_no_v_sync_and_fps_limits_gives_their_defaults()
        {
            File.WriteAllText(_path, OldSettingsJson);

            var settings = new ClientSettings(_path);

            Assert.That(settings.IsVsyncOn, Is.True);
            Assert.That(settings.FpsLimit, Is.EqualTo(FpsLimit.None));
            Assert.That(settings.BackgroundFpsLimit, Is.EqualTo(BackgroundFpsLimit.Fps30));
            Assert.That(settings.ThemeId, Is.EqualTo(ChosenTheme));
        }

        [Test]
        public void V_sync_and_fps_limits_are_read_again_after_a_restart_and_tell_once_per_change()
        {
            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.VsyncChanged += () => changes++;
            settings.FpsLimitChanged += () => changes++;
            settings.BackgroundFpsLimitChanged += () => changes++;

            settings.ChangeVsync(false);
            settings.ChangeFpsLimit(FpsLimit.Fps165);
            settings.ChangeBackgroundFpsLimit(BackgroundFpsLimit.Off);

            var restarted = new ClientSettings(_path);
            Assert.That(changes, Is.EqualTo(3));
            Assert.That(restarted.IsVsyncOn, Is.False);
            Assert.That(restarted.FpsLimit, Is.EqualTo(FpsLimit.Fps165));
            Assert.That(restarted.BackgroundFpsLimit, Is.EqualTo(BackgroundFpsLimit.Off));
        }

        [Test]
        public void With_no_saved_settings_and_with_an_old_file_the_window_mode_is_windowed()
        {
            Assert.That(new ClientSettings(_path).WindowMode, Is.EqualTo(WindowMode.Windowed));

            File.WriteAllText(_path, OldSettingsJson);

            Assert.That(new ClientSettings(_path).WindowMode, Is.EqualTo(WindowMode.Windowed));
        }

        [Test]
        public void With_no_saved_settings_and_with_an_old_file_the_ui_scale_is_auto()
        {
            Assert.That(new ClientSettings(_path).UiScale, Is.EqualTo(UiScale.Auto));

            File.WriteAllText(_path, OldSettingsJson);

            Assert.That(new ClientSettings(_path).UiScale, Is.EqualTo(UiScale.Auto));
        }

        [Test]
        public void A_chosen_ui_scale_is_saved_by_name_and_read_again_after_a_restart_and_tells_once()
        {
            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.UiScaleChanged += () => changes++;

            settings.ChangeUiScale(UiScale.Percent125);
            settings.ChangeUiScale(UiScale.Percent125);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(File.ReadAllText(_path), Does.Contain("\"Percent125\""));
            Assert.That(new ClientSettings(_path).UiScale, Is.EqualTo(UiScale.Percent125));
        }

        [TestCase("\"Percent42\"")]
        [TestCase("42")]
        public void A_ui_scale_that_is_not_defined_reads_as_auto_and_the_other_settings_keep_their_values(
            string savedScale)
        {
            File.WriteAllText(_path, $$"""{ "UiScale": {{savedScale}}, "AreMountsShown": false }""");

            using var log = new CaptureLog();
            var settings = new ClientSettings(_path);

            Assert.That(settings.UiScale, Is.EqualTo(UiScale.Auto));
            Assert.That(settings.AreMountsShown, Is.False);
        }

        [Test]
        public void With_no_saved_settings_there_is_no_saved_display()
        {
            Assert.That(new ClientSettings(_path).DisplayIndex, Is.Null);
        }

        [Test]
        public void A_chosen_display_is_read_again_after_a_restart()
        {
            new ClientSettings(_path).ChangeDisplay(0);

            Assert.That(new ClientSettings(_path).DisplayIndex, Is.EqualTo(0));
        }

        [Test]
        public void With_settings_that_do_not_parse_the_theme_is_navy()
        {
            File.WriteAllText(_path, "{ not json");

            using var log = new CaptureLog();

            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ThemeLibrary.NavyId));
            Assert.That(log.Errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void A_setting_that_does_not_read_gets_its_default_and_the_other_settings_keep_their_values()
        {
            File.WriteAllText(_path, """{ "ThemeId": 5, "AreMountsShown": false }""");

            using var log = new CaptureLog();
            var settings = new ClientSettings(_path);

            Assert.That(settings.ThemeId, Is.EqualTo(ThemeLibrary.NavyId));
            Assert.That(settings.AreMountsShown, Is.False);
            Assert.That(log.Errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void Map_layers_are_saved_by_name()
        {
            new ClientSettings(_path).RemoveMapLayer(MapLayer.FarNpcs);

            Assert.That(File.ReadAllText(_path), Does.Contain("\"AreaNames\"").And.Contain("\"MonsterAreas\""));
        }

        [Test]
        public void Map_layers_saved_as_numbers_by_an_old_client_still_read()
        {
            File.WriteAllText(_path, """{ "MapLayers": [ 0, 2 ] }""");

            Assert.That(new ClientSettings(_path).MapLayers,
                Is.EquivalentTo(new[] { MapLayer.AreaNames, MapLayer.MonsterAreas }));
        }

        [TestCase("\"Sea\"")]
        [TestCase("7")]
        public void An_enum_value_that_is_not_defined_gets_the_default_and_the_other_settings_keep_their_values(
            string savedLayer)
        {
            File.WriteAllText(_path, $$"""{ "MapLayers": [ {{savedLayer}} ], "AreMountsShown": false }""");

            using var log = new CaptureLog();
            var settings = new ClientSettings(_path);

            Assert.That(settings.MapLayers, Is.EquivalentTo(Enum.GetValues<MapLayer>()));
            Assert.That(settings.AreMountsShown, Is.False);
            Assert.That(log.Errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void Quest_auto_pin_is_on_by_default_and_is_read_again_for_its_server_only()
        {
            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.True);

            new ClientSettings(_path).ChangeQuestAutoPin(FirstServer, false);

            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.False);
            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(SecondServer), Is.True);

            new ClientSettings(_path).ChangeQuestAutoPin(FirstServer, true);

            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.True);
        }

        [Test]
        public void Pinned_quests_are_read_again_for_their_server_and_character_only()
        {
            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(FirstServer, "Hero"), Is.Empty);

            var settings = new ClientSettings(_path);
            settings.ChangePinnedQuestIds(FirstServer, "Hero", [726, 721]);
            settings.ChangePinnedQuestIds(FirstServer, "Sailor", [215]);
            settings.ChangePinnedQuestIds(FirstServer, "Hero", [721, 726, 216]);

            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(FirstServer, "Hero"),
                Is.EqualTo(new[] { 721, 726, 216 }));
            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(FirstServer, "Sailor"),
                Is.EqualTo(new[] { 215 }));
            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(SecondServer, "Hero"), Is.Empty);
        }

        [Test]
        public void A_change_in_one_client_is_kept_when_another_client_on_the_same_file_changes_another_setting()
        {
            var first = new ClientSettings(_path);
            var second = new ClientSettings(_path);

            first.ChangeTheme(ChosenTheme);
            second.RemoveMapLayer(MapLayer.FarNpcs);

            var restarted = new ClientSettings(_path);
            Assert.That(restarted.ThemeId, Is.EqualTo(ChosenTheme));
            Assert.That(restarted.MapLayers, Is.EquivalentTo(new[] { MapLayer.AreaNames, MapLayer.MonsterAreas }));
        }

        [Test]
        public void Quests_pinned_by_two_clients_for_two_characters_are_both_kept()
        {
            var first = new ClientSettings(_path);
            var second = new ClientSettings(_path);

            first.ChangePinnedQuestIds(FirstServer, "Hero", [726]);
            second.ChangePinnedQuestIds(FirstServer, "Sailor", [215]);

            var restarted = new ClientSettings(_path);
            Assert.That(restarted.FindPinnedQuestIds(FirstServer, "Hero"), Is.EqualTo(new[] { 726 }));
            Assert.That(restarted.FindPinnedQuestIds(FirstServer, "Sailor"), Is.EqualTo(new[] { 215 }));
        }

        [Test]
        public void Map_layers_hidden_by_two_clients_are_both_hidden()
        {
            var first = new ClientSettings(_path);
            var second = new ClientSettings(_path);

            first.RemoveMapLayer(MapLayer.FarNpcs);
            second.RemoveMapLayer(MapLayer.MonsterAreas);

            Assert.That(new ClientSettings(_path).MapLayers, Is.EquivalentTo(new[] { MapLayer.AreaNames }));
        }

        [Test]
        public void A_save_while_the_file_does_not_read_keeps_the_saved_settings()
        {
            new ClientSettings(_path).ChangeTheme(ChosenTheme);
            var settings = new ClientSettings(_path);

            using (var log = new CaptureLog())
            using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                settings.ChangeMountsShown(false);

                Assert.That(log.Errors, Has.Count.EqualTo(1));
            }

            Assert.That(settings.AreMountsShown, Is.False);
            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ChosenTheme));
        }

        [TestCaseSource(nameof(EveryResetSetting))]
        public void A_reset_setting_gets_its_default_and_keeps_it_after_a_restart(SettingReset setting)
        {
            var settings = new ClientSettings(_path);
            setting.Change(settings);
            setting.Reset(settings);

            Assert.That(setting.IsDefault(settings), Is.True);
            Assert.That(setting.IsDefault(new ClientSettings(_path)), Is.True);
        }

        [TestCaseSource(nameof(EveryResetSetting))]
        public void A_reset_keeps_the_other_settings_that_another_client_changed(SettingReset reset)
        {
            var stale = new ClientSettings(_path);
            var other = new ClientSettings(_path);

            foreach (var setting in EverySetting.Where(setting => setting.Name != reset.Name))
            {
                setting.Change(other);
            }

            reset.Reset(stale);

            var restarted = new ClientSettings(_path);
            Assert.That(EverySetting.Where(setting => setting.Name != reset.Name && !setting.IsChanged(restarted)),
                Is.Empty);
        }

        [Test]
        public void A_reset_of_hidden_mounts_shows_them_and_tells_once()
        {
            var settings = new ClientSettings(_path);
            settings.ChangeMountsShown(false);
            var changes = 0;
            settings.MountsShownChanged += () => changes++;
            settings.ResetMountsShown();
            settings.ResetMountsShown();

            Assert.That(changes, Is.EqualTo(1));
        }

        [TestCaseSource(nameof(EverySetting))]
        public void A_save_of_one_setting_keeps_the_other_settings_that_another_client_changed(SettingChange saved)
        {
            var stale = new ClientSettings(_path);
            var other = new ClientSettings(_path);

            foreach (var setting in EverySetting.Where(setting => setting != saved))
            {
                setting.Change(other);
            }

            saved.Change(stale);

            var restarted = new ClientSettings(_path);
            Assert.That(EverySetting.Where(setting => !setting.IsChanged(restarted)), Is.Empty);
        }

        public record SettingReset(
            string Name,
            Action<ClientSettings> Change,
            Action<ClientSettings> Reset,
            Func<ClientSettings, bool> IsDefault)
        {
            public override string ToString()
            {
                return Name;
            }
        }

        public record SettingChange(string Name, Action<ClientSettings> Change, Func<ClientSettings, bool> IsChanged)
        {
            public override string ToString()
            {
                return Name;
            }
        }

        [Test]
        public void With_no_saved_settings_the_music_volume_is_5_and_the_sound_volume_is_10()
        {
            var settings = new ClientSettings(_path);

            Assert.That(settings.MusicVolume, Is.EqualTo(5));
            Assert.That(settings.SoundVolume, Is.EqualTo(10));
        }

        [Test]
        public void With_no_saved_settings_the_background_audio_is_on()
        {
            Assert.That(new ClientSettings(_path).IsBackgroundAudioOn, Is.True);
        }

        [Test]
        public void Changed_volumes_are_read_again_after_a_restart()
        {
            var settings = new ClientSettings(_path);
            settings.ChangeMusicVolume(0);
            settings.ChangeSoundVolume(3);

            Assert.That(new ClientSettings(_path).MusicVolume, Is.EqualTo(0));
            Assert.That(new ClientSettings(_path).SoundVolume, Is.EqualTo(3));
        }

        [Test]
        public void A_volume_stays_from_0_to_10()
        {
            var settings = new ClientSettings(_path);
            settings.ChangeMusicVolume(11);
            settings.ChangeSoundVolume(-1);

            Assert.That(new ClientSettings(_path).MusicVolume, Is.EqualTo(10));
            Assert.That(new ClientSettings(_path).SoundVolume, Is.EqualTo(0));
        }

        [Test]
        public void A_volume_change_reports_a_change_only_when_a_volume_changes()
        {
            var settings = new ClientSettings(_path);
            var changes = 0;
            settings.VolumesChanged += () => changes++;
            settings.ChangeMusicVolume(3);
            settings.ChangeMusicVolume(3);
            settings.ChangeSoundVolume(12);
            settings.ChangeSoundVolume(4);

            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void A_saved_volume_out_of_range_is_read_as_the_nearest_volume()
        {
            File.WriteAllText(_path, """{ "MusicVolume": 20, "SoundVolume": -4 }""");

            var settings = new ClientSettings(_path);

            Assert.That(settings.MusicVolume, Is.EqualTo(10));
            Assert.That(settings.SoundVolume, Is.EqualTo(0));
        }
    }
}
