using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Contracts.Assets.Tests
{
    public class MapFileTests
    {
        private const int GraphChunkSize = 4;

        private const int GraphChunkCells = MapTile.CellsPerTile * GraphChunkSize;

        private const ushort LandRegion = 0x1;

        private const byte BlockedCell = 0x80;

        private static MapFileReader Read(MapFile map)
        {
            var stream = new MemoryStream();
            map.Write(stream);
            stream.Position = 0;
            return MapFileReader.Open(stream);
        }

        private static MapChunk FullyPopulatedChunk(int chunkSize)
        {
            var chunk = new MapChunk(chunkSize);

            for (var i = 0; i < chunk.Tiles.Length; i++)
            {
                chunk.Tiles[i] = new MapTile
                {
                    Height = i * 0.1f - 12.8f,
                    ColorR = (byte)i,
                    ColorG = (byte)(i + 1),
                    ColorB = (byte)(i + 2),
                    Layer0 = new MapTileLayer { TerrainId = 0, MaskIndex = 15 },
                    Layer1 = new MapTileLayer { TerrainId = 1, MaskIndex = (byte)(i % 16) },
                    Layer2 = new MapTileLayer { TerrainId = (byte)(i % 3), MaskIndex = 7 },
                    Layer3 = new MapTileLayer { TerrainId = 2, MaskIndex = 3 },
                    Region = (ushort)(1 << i % 15),
                    Island = (byte)(i % 201),
                    Cell00 = (byte)(0x80 | i % 64),
                    Cell10 = (byte)(0xC0 | i % 32),
                    Cell01 = (byte)(0x80 | i % 32),
                    Cell11 = (byte)(0xC0 | i % 64),
                };
            }

            chunk.Placements.Add(new MapPlacement
            {
                Kind = PlacementKind.Model,
                Id = 501,
                X = 100.5f,
                Y = 7f,
                HeightOffset = 0.2f,
                Yaw = 180f,
            });
            chunk.Placements.Add(new MapPlacement
            {
                Kind = PlacementKind.Effect,
                Id = 12,
                X = 64f,
                Y = 65f,
                HeightOffset = -1.5f,
                Yaw = 22.5f,
            });

            return chunk;
        }

        private static MapChunk LandChunk()
        {
            var chunk = new MapChunk(GraphChunkSize);

            for (var i = 0; i < chunk.Tiles.Length; i++)
            {
                chunk.Tiles[i].Region = LandRegion;
            }

            return chunk;
        }

        private static void BlockCellRow(MapChunk chunk, int cellRow)
        {
            for (var tileX = 0; tileX < GraphChunkSize; tileX++)
            {
                ref var tile = ref chunk.Tiles[((cellRow / MapTile.CellsPerTile) * GraphChunkSize) + tileX];

                if (cellRow % MapTile.CellsPerTile == 0)
                {
                    tile.Cell00 = BlockedCell;
                    tile.Cell10 = BlockedCell;
                }
                else
                {
                    tile.Cell01 = BlockedCell;
                    tile.Cell11 = BlockedCell;
                }
            }
        }

        [Test]
        public void A_map_with_every_layer_populated_round_trips()
        {
            var map = new MapFile(128, 128, 64);
            map.Chunks[1, 0] = FullyPopulatedChunk(64);
            map.Chunks[0, 1] = FullyPopulatedChunk(64);

            using var read = Read(map);

            Assert.That(read.ReadChunk(1, 0).Tiles, Is.EqualTo(map.Chunks[1, 0].Tiles));
            Assert.That(read.ReadChunk(0, 1).Tiles, Is.EqualTo(map.Chunks[0, 1].Tiles));
            Assert.That(read.ReadChunk(1, 0).Placements, Is.EqualTo(map.Chunks[1, 0].Placements));
            Assert.That(read.ReadChunk(0, 1).Placements, Is.EqualTo(map.Chunks[0, 1].Placements));
        }

        [Test]
        public void An_empty_chunk_reads_back_as_absent()
        {
            var map = new MapFile(128, 128, 64);
            map.Chunks[1, 0] = FullyPopulatedChunk(64);

            using var read = Read(map);

            Assert.That(read.HasChunk(1, 0), Is.True);
            Assert.That(read.ReadChunk(1, 0), Is.Not.Null);
            Assert.That(read.HasChunk(0, 0), Is.False);
            Assert.That(read.ReadChunk(0, 0), Is.Null);
            Assert.That(read.ReadChunk(0, 1), Is.Null);
            Assert.That(read.ReadChunk(1, 1), Is.Null);
        }

        [Test]
        public void A_chunk_outside_the_map_reads_back_as_absent()
        {
            var map = new MapFile(128, 128, 64);
            map.Chunks[0, 0] = FullyPopulatedChunk(64);

            using var read = Read(map);

            Assert.That(read.HasChunk(-1, 0), Is.False);
            Assert.That(read.ReadChunk(-1, 0), Is.Null);
            Assert.That(read.ReadChunk(0, 2), Is.Null);
        }

        [Test]
        public void One_chunk_reads_without_a_read_of_the_chunks_before_it()
        {
            var map = new MapFile(128, 128, 64);
            map.Chunks[0, 0] = FullyPopulatedChunk(64);
            map.Chunks[1, 1] = FullyPopulatedChunk(64);
            map.Chunks[1, 1].Tiles[0].Island = 42;

            using var read = Read(map);

            Assert.That(read.ReadChunk(1, 1).Tiles, Is.EqualTo(map.Chunks[1, 1].Tiles));
            Assert.That(read.ReadChunk(0, 0).Tiles, Is.EqualTo(map.Chunks[0, 0].Tiles));
        }

        [Test]
        public void A_placement_carries_kind_catalog_id_ground_position_height_offset_and_yaw()
        {
            var map = new MapFile(64, 64, 64);
            var chunk = new MapChunk(64);
            chunk.Placements.Add(new MapPlacement
            {
                Kind = PlacementKind.Model,
                Id = 1234,
                X = 12.5f,
                Y = 33.25f,
                HeightOffset = -0.75f,
                Yaw = 270f,
            });
            chunk.Placements.Add(new MapPlacement
            {
                Kind = PlacementKind.Effect,
                Id = 87,
                X = 1f,
                Y = 2f,
                HeightOffset = 0.1f,
                Yaw = 45.5f,
            });
            map.Chunks[0, 0] = chunk;

            using var read = Read(map);

            Assert.That(read.ReadChunk(0, 0).Placements, Is.EqualTo(chunk.Placements));
        }

        [Test]
        public void Placement_lists_are_variable_length_beyond_the_original_slot_limit()
        {
            var map = new MapFile(128, 64, 64);
            map.Chunks[0, 0] = new MapChunk(64);
            var crowded = new MapChunk(64);
            for (var i = 0; i < 40; i++)
            {
                crowded.Placements.Add(new MapPlacement { Kind = PlacementKind.Model, Id = i, X = i, Y = i });
            }

            map.Chunks[1, 0] = crowded;

            using var read = Read(map);

            Assert.That(read.ReadChunk(0, 0).Placements, Is.Empty);
            Assert.That(read.ReadChunk(1, 0).Placements, Is.EqualTo(crowded.Placements));
        }

        [Test]
        public void The_header_round_trips()
        {
            var map = new MapFile(896, 880, 64);
            map.AreaRules[1] = AreaRule.Safe;
            map.AreaRules[255] = AreaRule.Battle;
            map.ModelIds.AddRange([3, 501, 1234]);
            map.EffectIds.AddRange([12]);
            map.TerrainIds.AddRange([1, 22]);

            using var read = Read(map);

            Assert.That(read.Width, Is.EqualTo(896));
            Assert.That(read.Height, Is.EqualTo(880));
            Assert.That(read.ChunkSize, Is.EqualTo(64));
            Assert.That(read.ChunkCountX, Is.EqualTo(14));
            Assert.That(read.ChunkCountY, Is.EqualTo(14));
            Assert.That(read.AreaRules, Is.EqualTo(map.AreaRules));
            Assert.That(read.ModelIds, Is.EqualTo(new[] { 3, 501, 1234 }));
            Assert.That(read.EffectIds, Is.EqualTo(new[] { 12 }));
            Assert.That(read.TerrainIds, Is.EqualTo(new[] { 1, 22 }));
        }

        [Test]
        public void The_area_label_points_round_trip()
        {
            var map = new MapFile(896, 880, 64);
            map.AreaRules[1] = AreaRule.Safe;
            map.AreaLabels.AddRange([new AreaLabel(1, 120, 340), new AreaLabel(255, 895, 0)]);
            map.ModelIds.AddRange([3, 501]);
            map.Chunks[1, 0] = FullyPopulatedChunk(64);

            using var read = Read(map);

            Assert.That(read.AreaLabels, Is.EqualTo(map.AreaLabels));
            Assert.That(read.AreaRules, Is.EqualTo(map.AreaRules));
            Assert.That(read.ModelIds, Is.EqualTo(new[] { 3, 501 }));
            Assert.That(read.ReadChunk(1, 0).Tiles, Is.EqualTo(map.Chunks[1, 0].Tiles));
        }

        [Test]
        public void A_map_with_no_label_points_reads_as_a_map_with_no_labels()
        {
            using var read = Read(new MapFile(64, 64, 64));

            Assert.That(read.AreaLabels, Is.Empty);
        }

        [Test]
        public void An_area_has_no_rule_until_one_is_set()
        {
            using var read = Read(new MapFile(64, 64, 64));

            Assert.That(read.AreaRules, Has.Count.EqualTo(256).And.All.EqualTo(AreaRule.None));
        }

        private static long WrittenLength(Func<MapChunk> chunk)
        {
            var map = new MapFile(128, 128, 64);

            for (var y = 0; y < map.ChunkCountY; y++)
            {
                for (var x = 0; x < map.ChunkCountX; x++)
                {
                    map.Chunks[x, y] = chunk();
                }
            }

            using var stream = new MemoryStream();
            map.Write(stream);

            return stream.Length;
        }

        [Test]
        public void Ground_that_repeats_costs_almost_nothing()
        {
            var distinct = WrittenLength(() => FullyPopulatedChunk(64));
            var alike = WrittenLength(() => new MapChunk(64));

            Assert.That(alike * 20, Is.LessThan(distinct),
                "each chunk is compressed, so the ground a chunk pads itself with where nothing was " +
                "authored costs next to nothing");
        }

        [Test]
        public void A_chunk_that_a_wall_cuts_in_two_has_two_land_nodes_joined_only_to_the_nodes_they_touch()
        {
            var map = new MapFile(2 * GraphChunkSize, 2 * GraphChunkSize, GraphChunkSize);
            map.Chunks[0, 0] = LandChunk();
            map.Chunks[1, 0] = LandChunk();
            map.Chunks[0, 1] = LandChunk();
            BlockCellRow(map.Chunks[0, 0], 3);

            using var read = Read(map);
            var land = read.ReadNavigationGraph(MovementTerrain.Land);

            Assert.That(land.NodeCounts, Is.EqualTo(new byte[] { 2, 1, 1, 0 }));
            Assert.That(land.Centers, Is.EqualTo(new[]
            {
                new MapCell(3, 1), new MapCell(3, 5), new MapCell(11, 3), new MapCell(3, 11)
            }));
            Assert.That(land.Edges, Is.EquivalentTo(new[]
            {
                new NavigationEdge(0, 2, new MapCell(GraphChunkCells - 1, 1)),
                new NavigationEdge(1, 2, new MapCell(GraphChunkCells - 1, 5)),
                new NavigationEdge(1, 3, new MapCell(3, GraphChunkCells - 1)),
            }));
        }

        [Test]
        public void An_empty_chunk_has_one_sea_node_and_no_land_node()
        {
            var map = new MapFile(2 * GraphChunkSize, 2 * GraphChunkSize, GraphChunkSize);
            map.Chunks[0, 0] = LandChunk();

            using var read = Read(map);
            var land = read.ReadNavigationGraph(MovementTerrain.Land);
            var sea = read.ReadNavigationGraph(MovementTerrain.Sea);

            Assert.That(land.NodeCounts, Is.EqualTo(new byte[] { 1, 0, 0, 0 }));
            Assert.That(land.Edges, Is.Empty);
            Assert.That(sea.NodeCounts, Is.EqualTo(new byte[] { 0, 1, 1, 1 }));
            Assert.That(sea.Centers, Is.EqualTo(new[] { new MapCell(11, 3), new MapCell(3, 11), new MapCell(11, 11) }));
            Assert.That(sea.Edges, Is.EquivalentTo(new[]
            {
                new NavigationEdge(0, 2, new MapCell(11, GraphChunkCells - 1)),
                new NavigationEdge(1, 2, new MapCell(GraphChunkCells - 1, 11)),
            }));
        }

        [Test]
        public void Cells_past_the_map_edge_belong_to_no_node()
        {
            var map = new MapFile(GraphChunkSize + 1, GraphChunkSize, GraphChunkSize);

            using var read = Read(map);
            var sea = read.ReadNavigationGraph(MovementTerrain.Sea);

            Assert.That(sea.Centers, Is.EqualTo(new[] { new MapCell(3, 3), new MapCell(GraphChunkCells, 3) }));
            Assert.That(sea.Edges, Is.EqualTo(new[] { new NavigationEdge(0, 1, new MapCell(GraphChunkCells - 1, 3)) }));
        }

        [Test]
        public void A_map_file_with_no_graph_reads_as_a_map_with_no_graph()
        {
            const int graphFieldPosition = (4 * sizeof(int)) + MapFile.AreaCount + (4 * sizeof(int))
                                           + (2 * sizeof(uint));

            using var stream = new MemoryStream();
            new MapFile(64, 64, 64).Write(stream);
            stream.Position = graphFieldPosition;
            stream.Write(new byte[2 * sizeof(uint)]);
            stream.Position = 0;

            using var read = MapFileReader.Open(stream);

            Assert.That(read.ReadNavigationGraph(MovementTerrain.Land), Is.Null);
            Assert.That(read.ReadNavigationGraph(MovementTerrain.Sea), Is.Null);
        }

        [Test]
        public void A_map_file_has_no_graph_for_a_terrain_other_than_land_or_sea()
        {
            using var read = Read(new MapFile(64, 64, 64));

            Assert.That(read.ReadNavigationGraph(MovementTerrain.Any), Is.Null);
        }

        [Test]
        public void A_file_of_an_unknown_version_is_rejected()
        {
            using var stream = new MemoryStream();
            new MapFile(64, 64, 64).Write(stream);
            stream.Position = 0;
            stream.WriteByte(99);
            stream.Position = 0;

            Assert.That(() => MapFileReader.Open(stream), Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void A_file_with_no_chunk_size_is_rejected()
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(MapFile.Version);
                writer.Write(128);
                writer.Write(128);
                writer.Write(0);
            }

            stream.Position = 0;

            Assert.That(() => MapFileReader.Open(stream), Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void A_file_cut_inside_a_chunk_is_rejected_when_the_chunk_is_read()
        {
            var map = new MapFile(64, 64, 64);
            map.Chunks[0, 0] = FullyPopulatedChunk(64);

            var stream = new MemoryStream();
            map.Write(stream);
            stream.SetLength(stream.Length / 2);
            stream.Position = 0;

            using var read = MapFileReader.Open(stream);

            Assert.That(() => read.ReadChunk(0, 0), Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Disposing_the_reader_closes_the_stream()
        {
            var stream = new MemoryStream();
            new MapFile(64, 64, 64).Write(stream);
            stream.Position = 0;

            MapFileReader.Open(stream).Dispose();

            Assert.That(stream.CanRead, Is.False);
        }
    }
}
