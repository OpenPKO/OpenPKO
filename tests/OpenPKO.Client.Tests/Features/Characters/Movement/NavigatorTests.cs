using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Tests.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Tests.Features.Characters.Movement
{
    public class NavigatorTests
    {
        private const int ChunkSize = 16;

        private const ushort LandRegion = 0x1;

        private const byte BlockedCell = 0x80;

        private const float WalkStep = 8f;

        private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(100);

        [Test]
        public void A_wall_with_one_far_pass_gives_waypoints_through_the_pass()
        {
            var map = LandMap(16, 4);

            for (var tileX = 0; tileX < 16 * ChunkSize; tileX++)
            {
                if (tileX < 240 || tileX > 244)
                {
                    BlockTile(map, tileX, 32);
                }
            }

            var navigator = CreateNavigator(map);
            var target = new Vector2(8f, 56f);

            Assert.That(navigator.TryStart(new Vector2(8f, 8f), target), Is.True);

            var waypoints = Walk(navigator, new Vector2(8f, 8f));

            Assert.That(waypoints[^1], Is.EqualTo(target));
            Assert.That(waypoints, Has.Some.Matches<Vector2>(point => point.X > 224f && point.Y < 40f),
                "a waypoint is at the pass");
        }

        [Test]
        public void A_target_on_a_closed_island_gives_no_route()
        {
            var map = LandMap(8, 4);

            for (var offset = -10; offset <= 10; offset++)
            {
                BlockTile(map, 100 + offset, 30);
                BlockTile(map, 100 + offset, 50);
                BlockTile(map, 90, 40 + offset);
                BlockTile(map, 110, 40 + offset);
            }

            Assert.That(CreateNavigator(map).TryStart(new Vector2(8f, 8f), new Vector2(100f, 40f)),
                Is.False);
        }

        [Test]
        public void A_target_on_a_blocked_cell_moves_to_the_nearest_walkable_cell_within_8_tiles()
        {
            var map = LandMap(4, 4);

            BlockSquare(map, 40, 40, 3);

            var navigator = CreateNavigator(map);

            Assert.That(navigator.TryStart(new Vector2(8f, 8f), new Vector2(40.5f, 40.5f)), Is.True);

            var target = navigator.Target!.Value;

            Assert.That(target.DistanceTo(new Vector2(40.5f, 40.5f)), Is.InRange(3f, 4.5f));
            Assert.That(Walk(navigator, new Vector2(8f, 8f))[^1], Is.EqualTo(target));
        }

        [Test]
        public void A_target_with_no_walkable_cell_within_8_tiles_gives_no_route()
        {
            var map = LandMap(4, 4);

            BlockSquare(map, 40, 40, 9);

            Assert.That(CreateNavigator(map).TryStart(new Vector2(8f, 8f), new Vector2(40.5f, 40.5f)),
                Is.False);
        }

        [Test]
        public void Each_waypoint_is_at_most_8_chunks_ahead_and_the_last_waypoint_is_the_target()
        {
            var start = new Vector2(8f, 8f);
            var target = new Vector2(632f, 8f);
            var navigator = CreateNavigator(LandMap(40, 1));

            navigator.TryStart(start, target);

            var waypoints = Walk(navigator, start);
            var chunks = new List<int> { 0 };

            chunks.AddRange(waypoints.ConvertAll(waypoint => (int)waypoint.X / ChunkSize));

            Assert.That(waypoints, Has.Count.GreaterThan(1));
            Assert.That(waypoints[^1], Is.EqualTo(target));

            for (var index = 1; index < chunks.Count; index++)
            {
                Assert.That(chunks[index] - chunks[index - 1], Is.InRange(1, 8));
            }
        }

        [Test]
        public void The_next_waypoint_comes_when_16_m_of_the_leg_are_left()
        {
            var navigator = CreateNavigator(LandMap(40, 1));

            navigator.TryStart(new Vector2(8f, 8f), new Vector2(632f, 8f));

            var waypoint = navigator.Update(new Vector2(8f, 8f), isMoving: true, Frame).Waypoint!.Value;

            Assert.That(navigator.Update(waypoint - new Vector2(17f, 0f), isMoving: true, Frame),
                Is.EqualTo(NavigationStep.None));
            Assert.That(navigator.Update(waypoint - new Vector2(15f, 0f), isMoving: true, Frame).Waypoint!.Value.X,
                Is.GreaterThan(waypoint.X));
        }

        [Test]
        public void No_movement_for_500_ms_gives_the_same_waypoint_again_and_two_failed_tries_give_stuck()
        {
            var navigator = CreateNavigator(LandMap(40, 1));
            var position = new Vector2(8f, 8f);
            var halfStill = TimeSpan.FromMilliseconds(300);
            var still = TimeSpan.FromMilliseconds(500);

            navigator.TryStart(position, new Vector2(632f, 8f));

            var waypoint = navigator.Update(position, isMoving: false, Frame).Waypoint;

            Assert.That(navigator.Update(position, isMoving: false, halfStill), Is.EqualTo(NavigationStep.None));
            Assert.That(navigator.Update(position, isMoving: false, halfStill).Waypoint, Is.EqualTo(waypoint));
            Assert.That(navigator.Update(position, isMoving: false, still).Waypoint, Is.EqualTo(waypoint));
            Assert.That(navigator.Update(position, isMoving: false, still).IsStuck, Is.True);
            Assert.That(navigator.Target, Is.Null);
        }

        [Test]
        public void A_walk_that_ends_before_the_waypoint_gives_the_same_waypoint_again_at_once_with_no_failed_try()
        {
            var navigator = CreateNavigator(LandMap(40, 1));
            var position = new Vector2(8f, 8f);
            var walkEnd = position + new Vector2(20f, 0f);
            var still = TimeSpan.FromMilliseconds(500);

            navigator.TryStart(position, new Vector2(632f, 8f));

            var waypoint = navigator.Update(position, isMoving: false, Frame).Waypoint;

            Assert.That(navigator.Update(walkEnd, isMoving: true, Frame), Is.EqualTo(NavigationStep.None));
            Assert.That(navigator.Update(walkEnd, isMoving: false, Frame).Waypoint, Is.EqualTo(waypoint));
            Assert.That(navigator.Update(walkEnd, isMoving: false, still).Waypoint, Is.EqualTo(waypoint));
            Assert.That(navigator.Update(walkEnd, isMoving: false, still).Waypoint, Is.EqualTo(waypoint));
            Assert.That(navigator.Update(walkEnd, isMoving: false, still).IsStuck, Is.True);
        }

        [Test]
        public void Movement_after_a_failed_try_starts_the_tries_again()
        {
            var navigator = CreateNavigator(LandMap(40, 1));
            var position = new Vector2(8f, 8f);
            var moved = position + Vector2.Right;
            var still = TimeSpan.FromMilliseconds(500);

            navigator.TryStart(position, new Vector2(632f, 8f));
            navigator.Update(position, isMoving: false, Frame);
            navigator.Update(position, isMoving: false, still);
            navigator.Update(position, isMoving: false, still);
            navigator.Update(moved, isMoving: true, Frame);

            Assert.That(navigator.Update(moved, isMoving: false, still).Waypoint, Is.Not.Null);
            Assert.That(navigator.Update(moved, isMoving: false, still).Waypoint, Is.Not.Null);
        }

        [Test]
        public void A_position_near_the_target_gives_arrived()
        {
            var navigator = CreateNavigator(LandMap(4, 1));
            var target = new Vector2(50f, 8f);

            navigator.TryStart(new Vector2(8f, 8f), target);
            navigator.Update(new Vector2(8f, 8f), isMoving: true, Frame);

            Assert.That(navigator.Update(target + new Vector2(0.5f, 0f), isMoving: true, Frame).HasArrived, Is.True);
            Assert.That(navigator.Target, Is.Null);
        }

        [Test]
        public void A_position_jump_of_more_than_8_chunks_stops_the_navigator()
        {
            var navigator = CreateNavigator(LandMap(40, 1));

            navigator.TryStart(new Vector2(8f, 8f), new Vector2(632f, 8f));
            navigator.Update(new Vector2(8f, 8f), isMoving: true, Frame);

            Assert.That(navigator.Update(new Vector2(8f + (8 * ChunkSize) + 1f, 8f), isMoving: true, Frame),
                Is.EqualTo(NavigationStep.None));
            Assert.That(navigator.Target, Is.Null);
        }

        [Test]
        public void A_map_with_no_graph_gives_the_target_as_the_only_waypoint()
        {
            var map = LandMap(16, 4);

            for (var tileX = 0; tileX < 250; tileX++)
            {
                BlockTile(map, tileX, 32);
            }

            var grid = ReadWithNoGraph(map);
            var navigator = new Navigator(grid, MovementTerrain.Land,
                new Pathfinder(new Walkability(grid, CharacterControlType.Player, MovementTerrain.Land)));
            var target = new Vector2(8f, 56f);

            Assert.That(navigator.TryStart(new Vector2(8f, 8f), target), Is.True);
            Assert.That(navigator.Update(new Vector2(8f, 8f), isMoving: true, Frame).Waypoint, Is.EqualTo(target));
        }

        [Test]
        public void A_sea_walkability_uses_the_sea_graph_and_an_empty_chunk_is_open_sea()
        {
            var map = new MapFile(8 * ChunkSize, 2 * ChunkSize, ChunkSize);

            map.Chunks[3, 0] = LandChunk();

            var navigator = CreateNavigator(map, MovementTerrain.Sea);
            var target = new Vector2(120f, 8f);

            Assert.That(navigator.TryStart(new Vector2(8f, 8f), target), Is.True);

            var waypoints = Walk(navigator, new Vector2(8f, 8f));

            Assert.That(waypoints[^1], Is.EqualTo(target));
            Assert.That(waypoints, Has.Some.Matches<Vector2>(point => point.Y >= ChunkSize),
                "the route goes around the land chunk");
        }

        private static Navigator CreateNavigator(MapFile map, MovementTerrain terrain = MovementTerrain.Land)
        {
            var grid = WrittenMap.Read(map);

            return new Navigator(grid, terrain,
                new Pathfinder(new Walkability(grid, CharacterControlType.Player, terrain)));
        }

        private static MapGrid ReadWithNoGraph(MapFile map)
        {
            var graphFieldPosition = (4 * sizeof(int)) + MapFile.AreaCount + (4 * sizeof(int))
                                     + (2 * sizeof(uint) * map.ChunkCountX * map.ChunkCountY);
            var stream = new MemoryStream();

            map.Write(stream);
            stream.Position = graphFieldPosition;
            stream.Write(new byte[2 * sizeof(uint)]);
            stream.Position = 0;

            return new MapGrid(MapFileReader.Open(stream), 64);
        }

        private static List<Vector2> Walk(Navigator navigator, Vector2 position)
        {
            var waypoints = new List<Vector2>();
            Vector2? waypoint = null;

            for (var update = 0; update < 1000; update++)
            {
                var step = navigator.Update(position, isMoving: true, Frame);

                if (step.HasArrived)
                {
                    return waypoints;
                }

                if (step.Waypoint is { } next)
                {
                    waypoints.Add(next);
                    waypoint = next;
                }

                Assert.That(waypoint, Is.Not.Null, "the first update gives a waypoint");

                position = position.MoveToward(waypoint!.Value, WalkStep);
            }

            Assert.Fail("the walk did not arrive at the target");

            return waypoints;
        }

        private static MapFile LandMap(int chunkCountX, int chunkCountY)
        {
            var map = new MapFile(chunkCountX * ChunkSize, chunkCountY * ChunkSize, ChunkSize);

            for (var chunkY = 0; chunkY < chunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < chunkCountX; chunkX++)
                {
                    map.Chunks[chunkX, chunkY] = LandChunk();
                }
            }

            return map;
        }

        private static MapChunk LandChunk()
        {
            var chunk = new MapChunk(ChunkSize);

            for (var index = 0; index < chunk.Tiles.Length; index++)
            {
                chunk.Tiles[index].Region = LandRegion;
            }

            return chunk;
        }

        private static void BlockSquare(MapFile map, int centerX, int centerY, int radius)
        {
            for (var tileY = centerY - radius; tileY <= centerY + radius; tileY++)
            {
                for (var tileX = centerX - radius; tileX <= centerX + radius; tileX++)
                {
                    BlockTile(map, tileX, tileY);
                }
            }
        }

        private static void BlockTile(MapFile map, int tileX, int tileY)
        {
            ref var tile = ref map.Chunks[tileX / ChunkSize, tileY / ChunkSize]
                .Tiles[((tileY % ChunkSize) * ChunkSize) + (tileX % ChunkSize)];

            tile.Cell00 = BlockedCell;
            tile.Cell01 = BlockedCell;
            tile.Cell10 = BlockedCell;
            tile.Cell11 = BlockedCell;
        }
    }
}
