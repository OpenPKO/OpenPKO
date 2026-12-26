using System.Collections.Generic;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Maps
{
    public class ZoneWatcherTests
    {
        private const int ChunkSize = 4;

        private const ushort LandRegion = 0x1;

        private const ushort NotFightRegion = 0x2;

        private MapFile _mapFile;
        private List<Destination> _announced;
        private List<ZoneRule> _ruleChanges;

        [SetUp]
        public void SetUp()
        {
            _mapFile = new MapFile(ChunkSize, ChunkSize, ChunkSize);
            _mapFile.Chunks[0, 0] = new MapChunk(ChunkSize);
            _announced = [];
            _ruleChanges = [];
        }

        [Test]
        public void A_new_area_shows_its_banner()
        {
            SetTile(1, 1, area: 1, NotFightRegion);
            SetTile(2, 1, area: 2, NotFightRegion);
            var watcher = CreateWatcher(showsAreaNames: true);

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));

            Assert.That(_announced,
                Is.EqualTo(new[] { new Destination("Andes Forest Haven", ZoneType.Field, ZoneRule.Safe) }));
            Assert.That(_ruleChanges, Is.Empty);
        }

        [Test]
        public void The_first_tile_and_each_new_area_report_the_entered_area()
        {
            SetTile(1, 1, area: 1, NotFightRegion);
            SetTile(2, 1, area: 1, NotFightRegion);
            SetTile(3, 1, area: 2, NotFightRegion);
            var watcher = CreateWatcher(showsAreaNames: false);
            var entered = new List<byte>();
            watcher.AreaEntered += entered.Add;

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(3.5f, 1.5f));

            Assert.That(entered, Is.EqualTo(new byte[] { 1, 2 }));
        }

        [Test]
        public void A_map_that_does_not_show_area_names_shows_no_banner()
        {
            SetTile(1, 1, area: 1, NotFightRegion);
            SetTile(2, 1, area: 2, NotFightRegion);
            var watcher = CreateWatcher(showsAreaNames: false);

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));

            Assert.That(_announced, Is.Empty);
        }

        [Test]
        public void A_rule_change_in_the_same_area_sends_the_rule_and_shows_no_banner()
        {
            SetTile(1, 1, area: 1, NotFightRegion);
            SetTile(2, 1, area: 1, 0);
            var watcher = CreateWatcher(showsAreaNames: true);

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));

            Assert.That(_ruleChanges, Is.EqualTo(new[] { ZoneRule.Battle }));
            Assert.That(_announced, Is.Empty);
        }

        [Test]
        public void A_land_tile_with_no_area_keeps_the_area_and_shows_no_banner()
        {
            SetTile(1, 1, area: 1, LandRegion | NotFightRegion);
            SetTile(2, 1, area: 0, LandRegion | NotFightRegion);
            SetTile(3, 1, area: 1, LandRegion | NotFightRegion);
            var watcher = CreateWatcher(showsAreaNames: true);

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(3.5f, 1.5f));

            Assert.That(_announced, Is.Empty);
        }

        [Test]
        public void An_area_shows_its_banner_once_with_its_area_rule()
        {
            SetTile(1, 1, area: 1, LandRegion | NotFightRegion);
            SetTile(2, 1, area: 2, LandRegion | NotFightRegion);
            SetTile(3, 1, area: 2, LandRegion);
            _mapFile.AreaRules[1] = AreaRule.Safe;
            _mapFile.AreaRules[2] = AreaRule.Battle;
            var watcher = CreateWatcher(showsAreaNames: true);

            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(3.5f, 1.5f));

            Assert.That(_announced,
                Is.EqualTo(new[] { new Destination("Andes Forest Haven", ZoneType.Field, ZoneRule.Battle) }));
            Assert.That(_ruleChanges, Is.EqualTo(new[] { ZoneRule.Battle }));
        }

        [Test]
        public void A_change_of_the_map_flag_shows_the_banner_again_with_the_new_rule()
        {
            SetTile(1, 1, area: 2, LandRegion);
            _mapFile.AreaRules[2] = AreaRule.Battle;
            var watcher = CreateWatcher(showsAreaNames: true);
            var point = new Vector2(1.5f, 1.5f);
            watcher.CheckZoneAt(point);

            watcher.ChangePlayerKilling(PlayerKillingFlags.Map, point);
            watcher.ChangePlayerKilling(PlayerKillingFlags.Map | PlayerKillingFlags.Guild, point);
            watcher.ChangePlayerKilling(PlayerKillingFlags.Own, point);

            Assert.That(_announced, Is.EqualTo(new[]
            {
                new Destination("Andes Forest Haven", ZoneType.Field, ZoneRule.PlayerKilling),
                new Destination("Andes Forest Haven", ZoneType.Field, ZoneRule.Battle),
            }));
        }

        [Test]
        public void A_change_of_the_map_flag_shows_only_the_player_killing_banner_on_a_map_that_does_not_show_area_names()
        {
            SetTile(1, 1, area: 2, LandRegion);
            var watcher = CreateWatcher(showsAreaNames: false);
            var point = new Vector2(1.5f, 1.5f);
            watcher.CheckZoneAt(point);

            watcher.ChangePlayerKilling(PlayerKillingFlags.Map, point);
            watcher.ChangePlayerKilling(PlayerKillingFlags.None, point);

            Assert.That(_announced, Is.EqualTo(new[]
            {
                new Destination("Andes Forest Haven", ZoneType.Field, ZoneRule.PlayerKilling),
            }));
        }

        [Test]
        public void A_new_area_with_the_map_flag_shows_only_the_player_killing_banner_on_a_map_that_does_not_show_area_names()
        {
            SetTile(1, 1, area: 1, LandRegion);
            SetTile(2, 1, area: 2, LandRegion | NotFightRegion);
            SetTile(3, 1, area: 1, LandRegion);
            var watcher = CreateWatcher(showsAreaNames: false);
            watcher.CheckZoneAt(new Vector2(1.5f, 1.5f));
            watcher.ChangePlayerKilling(PlayerKillingFlags.Map, new Vector2(1.5f, 1.5f));
            _announced.Clear();

            watcher.CheckZoneAt(new Vector2(2.5f, 1.5f));
            watcher.CheckZoneAt(new Vector2(3.5f, 1.5f));

            Assert.That(_announced,
                Is.EqualTo(new[] { new Destination("Argent City", ZoneType.City, ZoneRule.PlayerKilling) }));
        }

        private ZoneWatcher CreateWatcher(bool showsAreaNames)
        {
            var map = new MapEntry
            {
                Id = 1, Name = "garner", DisplayName = "Ascaron", ShowsAreaNames = showsAreaNames
            };
            var areas = new AreaTable([
                new AreaEntry { Id = 1, Name = "Argent City", Kind = AreaKind.City },
                new AreaEntry { Id = 2, Name = "Andes Forest Haven" }
            ]);
            var mapGrid = WrittenMap.Read(_mapFile);
            var watcher = new ZoneWatcher(map, mapGrid, new DestinationLookup(map, areas, mapGrid,
                mapName => $"{mapName} Sea Region"));

            watcher.AreaAnnounced += _announced.Add;
            watcher.RuleChanged += _ruleChanges.Add;

            return watcher;
        }

        private void SetTile(int tileX, int tileY, byte area, int region)
        {
            _mapFile.Chunks[0, 0].Tiles[(tileY * ChunkSize) + tileX] = new MapTile
            {
                Island = area,
                Region = (ushort)region,
            };
        }
    }
}
