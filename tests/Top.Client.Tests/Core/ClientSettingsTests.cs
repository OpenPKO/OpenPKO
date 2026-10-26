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
        public void With_settings_that_do_not_parse_the_theme_is_navy()
        {
            File.WriteAllText(_path, "{ not json");

            using var log = new CaptureLog();

            Assert.That(new ClientSettings(_path).ThemeId, Is.EqualTo(ThemeLibrary.NavyId));
            Assert.That(log.Errors, Has.Count.EqualTo(1));
        }
    }
}
