using Godot;
using NUnit.Framework;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Contracts.Assets.Maps;
using Top.Contracts.Tables.Characters;

namespace Top.Client.Tests.Features.Characters.Movement
{
    public class PathfinderTests
    {
        private const int MapSize = 16;

        private const ushort LandRegion = 0x1;

        private const byte BlockedCell = 0x80;

        private static readonly Vector2 Start = new(2f, 2f);

        private MapFile _mapFile;
        private Pathfinder _pathfinder;

        [SetUp]
        public void SetUp()
        {
            _mapFile = new MapFile(MapSize, MapSize, MapSize);
            _mapFile.Chunks[0, 0] = new MapChunk(MapSize);

            for (var index = 0; index < MapSize * MapSize; index++)
            {
                _mapFile.Chunks[0, 0].Tiles[index].Region = LandRegion;
            }

            _pathfinder = new Pathfinder(new Walkability(new MapGrid(_mapFile), CharacterControlType.Player,
                MovementTerrain.Land)) { WindowSize = 2 * 2 * MapSize };
        }

        [Test]
        public void A_reachable_target_gives_a_path_that_ends_at_the_target()
        {
            var path = _pathfinder.FindReachablePath(Start, new Vector2(5f, 9f));

            Assert.That(path[0], Is.EqualTo(Start));
            Assert.That(path[^1].DistanceTo(new Vector2(5f, 9f)), Is.LessThan(0.5f));
        }

        [Test]
        public void A_target_in_the_window_behind_a_closed_wall_gives_no_path()
        {
            BlockColumn(8);

            Assert.That(_pathfinder.FindReachablePath(Start, new Vector2(12f, 5f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void A_ground_click_search_behind_a_closed_wall_still_walks_toward_the_target()
        {
            BlockColumn(8);

            Assert.That(_pathfinder.FindPath(Start, new Vector2(12f, 5f)), Has.Length.GreaterThan(1));
        }

        [Test]
        public void A_target_on_a_blocked_tile_next_to_open_ground_gives_a_path_to_the_open_ground()
        {
            BlockTile(6, 6);

            var path = _pathfinder.FindReachablePath(Start, new Vector2(6.5f, 6.5f));

            Assert.That(path, Has.Length.GreaterThan(1));
            Assert.That(path[^1].DistanceTo(new Vector2(6.5f, 6.5f)), Is.LessThan(1.5f));
        }

        [Test]
        public void A_reachable_target_out_of_the_window_gives_a_path_that_ends_at_the_target()
        {
            _pathfinder.WindowSize = 8;

            var path = _pathfinder.FindReachablePath(Start, new Vector2(12f, 2f));

            Assert.That(path[0], Is.EqualTo(Start));
            Assert.That(path[^1].DistanceTo(new Vector2(12f, 2f)), Is.LessThan(0.5f));
        }

        [Test]
        public void A_target_out_of_the_window_behind_a_closed_wall_gives_no_path()
        {
            _pathfinder.WindowSize = 8;
            BlockColumn(8);

            Assert.That(_pathfinder.FindReachablePath(Start, new Vector2(12f, 2f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void A_target_farther_than_the_maximum_search_gives_no_path()
        {
            _pathfinder.WindowSize = 8;
            _pathfinder.MaximumReachableWindowSize = 16;

            Assert.That(_pathfinder.FindReachablePath(Start, new Vector2(12f, 2f)), Is.EqualTo(new[] { Start }));
        }

        private void BlockColumn(int tileX)
        {
            for (var tileY = 0; tileY < MapSize; tileY++)
            {
                BlockTile(tileX, tileY);
            }
        }

        private void BlockTile(int tileX, int tileY)
        {
            ref var tile = ref _mapFile.Chunks[0, 0].Tiles[(tileY * MapSize) + tileX];

            tile.Cell00 = BlockedCell;
            tile.Cell01 = BlockedCell;
            tile.Cell10 = BlockedCell;
            tile.Cell11 = BlockedCell;
        }
    }
}
