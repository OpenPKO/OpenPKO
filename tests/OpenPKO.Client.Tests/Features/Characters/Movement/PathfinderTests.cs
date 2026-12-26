using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Tests.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Tests.Features.Characters.Movement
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

            _pathfinder = null;
        }

        private Pathfinder Pathfinder => _pathfinder ??= CreatePathfinder(_mapFile, chunkCacheCapacity: 1);

        private static Pathfinder CreatePathfinder(MapFile mapFile, int chunkCacheCapacity)
        {
            return new Pathfinder(new Walkability(WrittenMap.Read(mapFile, chunkCacheCapacity),
                CharacterControlType.Player, MovementTerrain.Land)) { WindowSize = 2 * 2 * MapSize };
        }

        [Test]
        public void A_target_with_a_complete_path_gives_a_path_that_ends_at_the_target()
        {
            var path = Pathfinder.FindCompletePath(Start, new Vector2(5f, 9f));

            Assert.That(path[0], Is.EqualTo(Start));
            Assert.That(path[^1].DistanceTo(new Vector2(5f, 9f)), Is.LessThan(0.5f));
        }

        [Test]
        public void A_target_in_the_window_behind_a_closed_wall_gives_no_path()
        {
            BlockColumn(8);

            Assert.That(Pathfinder.FindCompletePath(Start, new Vector2(12f, 5f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void A_ground_click_search_behind_a_closed_wall_still_walks_toward_the_target()
        {
            BlockColumn(8);

            Assert.That(Pathfinder.FindPath(Start, new Vector2(12f, 5f)), Has.Length.GreaterThan(1));
        }

        [Test]
        public void A_target_on_a_blocked_tile_next_to_open_ground_gives_a_path_to_the_open_ground()
        {
            BlockTile(6, 6);

            var path = Pathfinder.FindCompletePath(Start, new Vector2(6.5f, 6.5f));

            Assert.That(path, Has.Length.GreaterThan(1));
            Assert.That(path[^1].DistanceTo(new Vector2(6.5f, 6.5f)), Is.LessThan(1.5f));
        }

        [Test]
        public void A_target_with_a_complete_path_out_of_the_window_gives_a_path_that_ends_at_the_target()
        {
            Pathfinder.WindowSize = 8;

            var path = Pathfinder.FindCompletePath(Start, new Vector2(12f, 2f));

            Assert.That(path[0], Is.EqualTo(Start));
            Assert.That(path[^1].DistanceTo(new Vector2(12f, 2f)), Is.LessThan(0.5f));
        }

        [Test]
        public void A_target_out_of_the_window_behind_a_closed_wall_gives_no_path()
        {
            BlockColumn(8);
            Pathfinder.WindowSize = 8;

            Assert.That(Pathfinder.FindCompletePath(Start, new Vector2(12f, 2f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void A_window_search_gives_a_complete_path_only_to_a_target_in_the_window()
        {
            var target = new Vector2(5f, 2f);

            Assert.That(Pathfinder.FindCompletePathInWindow(Start, target)[^1].DistanceTo(target), Is.LessThan(0.5f));

            BlockColumn(8);
            _pathfinder = null;

            Assert.That(Pathfinder.FindCompletePathInWindow(Start, new Vector2(12f, 2f)), Is.EqualTo(new[] { Start }));

            Pathfinder.WindowSize = 8;

            Assert.That(Pathfinder.FindCompletePathInWindow(Start, new Vector2(7f, 2f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void The_first_reachable_point_is_the_first_one_in_the_window_that_no_wall_closes_off()
        {
            var behindWall = new Vector2(9.25f, 2f);
            var beforeWall = new Vector2(7f, 9f);

            BlockColumn(8);

            Assert.That(Pathfinder.FindFirstReachablePoint(Start, [behindWall, beforeWall, new Vector2(4f, 2f)]),
                Is.EqualTo(beforeWall));
            Assert.That(Pathfinder.FindFirstReachablePoint(Start, [behindWall]), Is.Null);
            Assert.That(Pathfinder.FindFirstReachablePoint(Start, []), Is.Null);

            Pathfinder.WindowSize = 8;

            Assert.That(Pathfinder.FindFirstReachablePoint(Start, [beforeWall, new Vector2(3f, 2f)]),
                Is.EqualTo(new Vector2(3f, 2f)));
        }

        [Test]
        public void A_target_farther_than_the_maximum_search_gives_no_path()
        {
            Pathfinder.WindowSize = 8;
            Pathfinder.MaximumSearchWindowSize = 16;

            Assert.That(Pathfinder.FindCompletePath(Start, new Vector2(12f, 2f)), Is.EqualTo(new[] { Start }));
        }

        [Test]
        public void A_search_over_more_chunks_than_the_chunk_cache_holds_still_finds_its_path()
        {
            var mapFile = new MapFile(MapSize, MapSize, 1);

            for (var chunkY = 0; chunkY < MapSize; chunkY++)
            {
                for (var chunkX = 0; chunkX < MapSize; chunkX++)
                {
                    mapFile.Chunks[chunkX, chunkY] = new MapChunk(1);
                    mapFile.Chunks[chunkX, chunkY].Tiles[0].Region = LandRegion;

                    if (chunkX == 8 && chunkY != 12)
                    {
                        Block(ref mapFile.Chunks[chunkX, chunkY].Tiles[0]);
                    }
                }
            }

            var path = CreatePathfinder(mapFile, chunkCacheCapacity: 4).FindCompletePath(Start, new Vector2(12f, 5f));

            Assert.That(path[^1].DistanceTo(new Vector2(12f, 5f)), Is.LessThan(0.5f));
            Assert.That(path, Has.Some.Matches<Vector2>(point => point.Y > 11f),
                "the path goes through the gap in the wall");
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
            Block(ref _mapFile.Chunks[0, 0].Tiles[(tileY * MapSize) + tileX]);
        }

        private static void Block(ref MapTile tile)
        {
            tile.Cell00 = BlockedCell;
            tile.Cell01 = BlockedCell;
            tile.Cell10 = BlockedCell;
            tile.Cell11 = BlockedCell;
        }
    }
}
