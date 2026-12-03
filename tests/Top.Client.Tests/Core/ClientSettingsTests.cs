using System;
using System.IO;
using NUnit.Framework;
using Top.Client.Core;
using Top.Client.Features.Maps.Views;
using Top.Client.UI.Theming;

namespace Top.Client.Tests.Core
{
    public class ClientSettingsTests
    {
        private const string ChosenTheme = "test:chosen";

        private const string FirstServer = "127.0.0.1:1973";

        private const string SecondServer = "10.0.0.2:1973";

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
        public void Mounts_show_by_default_and_a_hidden_mounts_option_is_read_again_after_a_restart()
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
        public void With_settings_that_do_not_parse_the_theme_is_navy()
        {
            File.WriteAllText(_path, "{ not json");

            using var log = new CaptureLog();

            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ThemeLibrary.NavyId));
            Assert.That(log.Errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void Quest_auto_pin_is_off_by_default_and_is_read_again_for_its_server_only()
        {
            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.False);

            new ClientSettings(_path).ChangeQuestAutoPin(FirstServer, true);

            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.True);
            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(SecondServer), Is.False);

            new ClientSettings(_path).ChangeQuestAutoPin(FirstServer, false);

            Assert.That(new ClientSettings(_path).IsQuestAutoPinOn(FirstServer), Is.False);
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
            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(FirstServer, "Sailor"), Is.EqualTo(new[] { 215 }));
            Assert.That(new ClientSettings(_path).FindPinnedQuestIds(SecondServer, "Hero"), Is.Empty);
        }
    }
}
