using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.Tables;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;
using Converted = OpenPKO.Contracts.Assets.Maps;
using Original = OpenPKO.Legacy.MindPower.World;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    /// <summary>
    /// Builds a converted map from a .map terrain file and its .obj objects.
    /// Both tile record versions convert, in meters and degrees.
    /// </summary>
    public class MapBuilder(Original.MapFile terrain, Original.ObjFile objects, Table<TerrainInfoRecord> terrains,
        int chunkSize = MapBuilder.DefaultChunkSize, SwitchEdges switchEdges = SwitchEdges.None)
    {
        public const int DefaultChunkSize = 16;

        private const int ModelKind = 0;
        private const int EffectKind = 1;
        private const int IdMask = 0x3FFF;
        private const int WhirlpoolId = 6;
        private const int Centimeters = 100;
        private const float RadianHundredths = 100f;
        private const ushort LandRegion = 0x1;
        private const ushort NotFightRegion = 0x2;
        private const int NoArea = 0;

        /// <summary>
        /// The base layer always covers fully. The earlier record's own value is
        /// dropped, as TileInfo_8To5 drops it (MPMapDef.h).
        /// </summary>
        private const byte BaseMask = 15;

        private readonly HashSet<byte> _reported = [];

        private int _offMap;
        private int _unknownKind;

        public Converted.MapFile Build()
        {
            var countX = ChunkCount(terrain.Width);
            var countY = ChunkCount(terrain.Height);
            var chunks = new Converted.MapChunk[countX, countY];

            for (var chunkY = 0; chunkY < countY; chunkY++)
            {
                for (var chunkX = 0; chunkX < countX; chunkX++)
                {
                    var originX = chunkX * chunkSize;
                    var originY = chunkY * chunkSize;

                    chunks[chunkX, chunkY] = HasTerrain(originX, originY) ? Chunk(originX, originY) : null;
                }
            }

            var map = new Converted.MapFile(terrain.Width, terrain.Height, chunkSize);

            Array.Copy(chunks, map.Chunks, chunks.Length);

            Place(map);
            ListAreaRules(map);
            ListAreaLabels(map);
            ListIds(map);

            return map;
        }

        private static void ListAreaLabels(Converted.MapFile map)
        {
            var landAreaIds = FindLandAreaIds(map);
            var largestParts = new AreaPart[Converted.MapFile.AreaCount];
            var pending = new Stack<int>();

            for (var start = 0; start < landAreaIds.Length; start++)
            {
                var areaId = landAreaIds[start];

                if (areaId == NoArea)
                {
                    continue;
                }

                var part = new AreaPart(0, 0, 0);

                landAreaIds[start] = NoArea;
                pending.Push(start);

                while (pending.TryPop(out var index))
                {
                    var x = index % map.Width;
                    var y = index / map.Width;

                    part = new AreaPart(part.Count + 1, part.SumX + x, part.SumY + y);

                    PushSameArea(landAreaIds, pending, areaId, x > 0, index - 1);
                    PushSameArea(landAreaIds, pending, areaId, x < map.Width - 1, index + 1);
                    PushSameArea(landAreaIds, pending, areaId, y > 0, index - map.Width);
                    PushSameArea(landAreaIds, pending, areaId, y < map.Height - 1, index + map.Width);
                }

                if (part.Count > largestParts[areaId].Count)
                {
                    largestParts[areaId] = part;
                }
            }

            for (var areaId = NoArea + 1; areaId < Converted.MapFile.AreaCount; areaId++)
            {
                var part = largestParts[areaId];

                if (part.Count > 0)
                {
                    map.AreaLabels.Add(new Converted.AreaLabel((byte)areaId, (ushort)(part.SumX / part.Count),
                        (ushort)(part.SumY / part.Count)));
                }
            }
        }

        private static byte[] FindLandAreaIds(Converted.MapFile map)
        {
            var areaIds = new byte[map.Width * map.Height];

            for (var chunkY = 0; chunkY < map.ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < map.ChunkCountX; chunkX++)
                {
                    var chunk = map.Chunks[chunkX, chunkY];

                    if (chunk == null)
                    {
                        continue;
                    }

                    for (var tileY = 0; tileY < map.ChunkSize; tileY++)
                    {
                        for (var tileX = 0; tileX < map.ChunkSize; tileX++)
                        {
                            var x = (chunkX * map.ChunkSize) + tileX;
                            var y = (chunkY * map.ChunkSize) + tileY;
                            var tile = chunk.Tiles[(tileY * map.ChunkSize) + tileX];

                            if (x < map.Width && y < map.Height && (tile.Region & LandRegion) != 0)
                            {
                                areaIds[(y * map.Width) + x] = tile.Island;
                            }
                        }
                    }
                }
            }

            return areaIds;
        }

        private static void PushSameArea(byte[] landAreaIds, Stack<int> pending, byte areaId, bool isOnMap,
            int index)
        {
            if (isOnMap && landAreaIds[index] == areaId)
            {
                landAreaIds[index] = NoArea;
                pending.Push(index);
            }
        }

        private static void ListAreaRules(Converted.MapFile map)
        {
            var safeCounts = new int[Converted.MapFile.AreaCount];
            var battleCounts = new int[Converted.MapFile.AreaCount];

            foreach (var tile in FindKeptTiles(map))
            {
                if ((tile.Region & LandRegion) != 0)
                {
                    var counts = (tile.Region & NotFightRegion) != 0 ? safeCounts : battleCounts;

                    counts[tile.Island]++;
                }
            }

            for (var areaId = NoArea + 1; areaId < Converted.MapFile.AreaCount; areaId++)
            {
                if (safeCounts[areaId] + battleCounts[areaId] > 0)
                {
                    map.AreaRules[areaId] = safeCounts[areaId] > battleCounts[areaId]
                        ? Converted.AreaRule.Safe
                        : Converted.AreaRule.Battle;
                }
            }
        }

        private static void ListIds(Converted.MapFile map)
        {
            map.ModelIds.AddRange(FindPlacementIds(map, Converted.PlacementKind.Model));
            map.EffectIds.AddRange(FindPlacementIds(map, Converted.PlacementKind.Effect));
            map.TerrainIds.AddRange(FindKeptTiles(map)
                .SelectMany(tile => new[] { tile.Layer0, tile.Layer1, tile.Layer2, tile.Layer3 })
                .Where(layer => layer.TerrainId != 0)
                .Select(layer => (int)layer.TerrainId)
                .Distinct()
                .Order());
        }

        private static IEnumerable<int> FindPlacementIds(Converted.MapFile map, Converted.PlacementKind kind)
        {
            return FindKeptChunks(map)
                .SelectMany(chunk => chunk.Placements)
                .Where(placement => placement.Kind == kind)
                .Select(placement => placement.Id)
                .Distinct()
                .Order();
        }

        private static IEnumerable<Converted.MapTile> FindKeptTiles(Converted.MapFile map)
        {
            return FindKeptChunks(map).SelectMany(chunk => chunk.Tiles);
        }

        private static IEnumerable<Converted.MapChunk> FindKeptChunks(Converted.MapFile map)
        {
            return map.Chunks.Cast<Converted.MapChunk>().Where(chunk => chunk != null);
        }

        private int ChunkCount(int tiles)
        {
            return (tiles + chunkSize - 1) / chunkSize;
        }

        /// <summary>
        /// The current record packs color as B5G6R5, not R5G6B5
        /// (LW_RGB565TODWORD, MapDataVer.cpp). The earlier one stores 0xAARRGGBB.
        /// </summary>
        private static uint PackedColor(Original.MapTile tile, bool oldFormat)
        {
            if (oldFormat)
            {
                return tile.Color888;
            }

            var packed = (ushort)tile.Color565;
            var red = (uint)((packed & 0x001F) << 3);
            var green = (uint)((packed & 0x07E0) >> 3);
            var blue = (uint)((packed & 0xF800) >> 8);

            return (red << 16) | (green << 8) | blue;
        }

        private Converted.MapChunk Chunk(int originX, int originY)
        {
            var chunk = new Converted.MapChunk(chunkSize);

            for (var y = 0; y < chunkSize; y++)
            {
                for (var x = 0; x < chunkSize; x++)
                {
                    chunk.Tiles[(y * chunkSize) + x] = Tile(originX + x, originY + y);
                }
            }

            return chunk;
        }

        private bool HasTerrain(int originX, int originY)
        {
            var firstX = originX / terrain.SectionWidth;
            var firstY = originY / terrain.SectionHeight;
            var lastX = Math.Min((originX + chunkSize - 1) / terrain.SectionWidth, terrain.SectionCountX - 1);
            var lastY = Math.Min((originY + chunkSize - 1) / terrain.SectionHeight, terrain.SectionCountY - 1);

            for (var sectionY = firstY; sectionY <= lastY; sectionY++)
            {
                for (var sectionX = firstX; sectionX <= lastX; sectionX++)
                {
                    if (terrain.Sections[(sectionY * terrain.SectionCountX) + sectionX] != null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private Converted.MapTile Tile(int x, int y)
        {
            var source = OriginalTile(x, y);

            if (source == null)
            {
                return Converted.MapTile.Underwater;
            }

            var oldFormat = terrain.IsOldFormat;
            var color = PackedColor(source, oldFormat);

            return new Converted.MapTile
            {
                Height = (oldFormat ? source.HeightCm : source.HeightStep * 10) / (float)Centimeters,
                ColorR = (byte)((color >> 16) & 0xFF),
                ColorG = (byte)((color >> 8) & 0xFF),
                ColorB = (byte)(color & 0xFF),
                Layer0 = Layer(source.Texture0, BaseMask),
                Layer1 = Layer(source.Texture1, source.Alpha1),
                Layer2 = Layer(source.Texture2, source.Alpha2),
                Layer3 = Layer(source.Texture3, source.Alpha3),
                Region = (ushort)source.Region,
                Island = source.Island,
                Cell00 = source.Block[0],
                Cell10 = source.Block[1],
                Cell01 = source.Block[2],
                Cell11 = source.Block[3],
            };
        }

        private Original.MapTile OriginalTile(int x, int y)
        {
            var sectionX = x / terrain.SectionWidth;
            var sectionY = y / terrain.SectionHeight;

            if (sectionX >= terrain.SectionCountX || sectionY >= terrain.SectionCountY)
            {
                return null;
            }

            var section = terrain.Sections[(sectionY * terrain.SectionCountX) + sectionX];

            return section?.Tiles[((y % terrain.SectionHeight) * terrain.SectionWidth)
                                  + (x % terrain.SectionWidth)];
        }

        private Converted.MapTileLayer Layer(byte terrainId, byte mask)
        {
            if (terrainId == 0)
            {
                return default;
            }

            if (terrains == null || !terrains.TryGetById(terrainId, out var row) || string.IsNullOrEmpty(row.Name))
            {
                if (_reported.Add(terrainId))
                {
                    Log.Warning($"no terraininfo row {terrainId}, leaving the layer unpainted");
                }

                return default;
            }

            return new Converted.MapTileLayer
            {
                TerrainId = terrainId,
                MaskIndex = mask,
            };
        }

        /// <summary>
        /// Object positions are relative to their section, so the section corner
        /// is added back (CSceneObjFile::ReadSectionObjInfo, SceneObjFile.cpp).
        /// The object file keeps its own sections, so an object such as a whirlpool
        /// on the map edge can stand where no terrain section was written. Such an
        /// object gets a chunk of underwater tiles.
        /// </summary>
        private void Place(Converted.MapFile map)
        {
            if (objects?.Sections == null)
            {
                return;
            }

            for (var i = 0; i < objects.Sections.Length; i++)
            {
                var section = objects.Sections[i];

                if (section?.Objects == null)
                {
                    continue;
                }

                var originX = (i % objects.SectionCountX) * objects.SectionWidth * Centimeters;
                var originY = (i / objects.SectionCountX) * objects.SectionHeight * Centimeters;

                foreach (var placed in section.Objects)
                {
                    Place(map, placed, originX, originY);
                }
            }

            if (_unknownKind > 0)
            {
                Log.Warning($"dropped {_unknownKind} placements of a kind the map format has no record for");
            }

            if (_offMap > 0)
            {
                Log.Warning($"dropped {_offMap} placements standing past the map edge");
            }
        }

        /// <summary>
        /// The original puts the edge whirlpools past the line where the server
        /// switches the map, out of a ship's view. On that line they show the player
        /// where the ship goes to the next map.
        /// </summary>
        private float MoveOntoSwitchLine(float x)
        {
            var westLine = SeaMapSwitch.SwitchDistance;
            var eastLine = terrain.Width - SeaMapSwitch.SwitchDistance;

            if (switchEdges.HasFlag(SwitchEdges.West) && x < westLine)
            {
                return westLine;
            }

            return switchEdges.HasFlag(SwitchEdges.East) && x > eastLine ? eastLine : x;
        }

        private void Place(Converted.MapFile map, Original.SceneObject placed, int originX, int originY)
        {
            var kind = ((ushort)placed.TypeId >> 14) & 3;

            if (kind != ModelKind && kind != EffectKind)
            {
                _unknownKind++;

                return;
            }

            var id = placed.TypeId & IdMask;
            var x = (placed.X + originX) / (float)Centimeters;
            var y = (placed.Y + originY) / (float)Centimeters;

            if (kind == ModelKind && id == WhirlpoolId)
            {
                x = MoveOntoSwitchLine(x);
            }

            var chunkX = (int)Math.Floor(x / chunkSize);
            var chunkY = (int)Math.Floor(y / chunkSize);

            if (chunkX < 0 || chunkY < 0 || chunkX >= map.ChunkCountX || chunkY >= map.ChunkCountY)
            {
                _offMap++;

                return;
            }

            map.Chunks[chunkX, chunkY] ??= Chunk(chunkX * chunkSize, chunkY * chunkSize);
            map.Chunks[chunkX, chunkY].Placements.Add(new Converted.MapPlacement
            {
                Kind = kind == ModelKind ? Converted.PlacementKind.Model : Converted.PlacementKind.Effect,
                Id = id,
                X = x,
                Y = y,
                HeightOffset = placed.HeightOff / (float)Centimeters,
                Yaw = kind == ModelKind
                    ? placed.YawAngle
                    : (placed.YawAngle / RadianHundredths) * (180f / MathF.PI),
            });
        }

        private readonly record struct AreaPart(int Count, long SumX, long SumY);
    }
}
