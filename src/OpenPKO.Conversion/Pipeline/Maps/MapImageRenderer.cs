using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Assets.Models.Materials;
using OpenPKO.Contracts.Tables.World;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    public class MapImageRenderer
    {
        public const int PartTiles = 256;

        public const int PixelsPerMeter = 2;

        private const int Supersample = 2;
        private const int SamplesPerMeter = PixelsPerMeter * Supersample;
        private const int PartSamples = PartTiles * SamplesPerMeter;
        private const int TilesPerTexture = 4;
        private const int TextureSamples = TilesPerTexture * SamplesPerMeter;
        private const int MaskAtlasColumns = 4;
        private const float MaskSize = 1f / MaskAtlasColumns;
        private const float MaskInset = 0.01f;
        private const int CellsPerTile = 2;
        private const byte CellSignBit = 0x40;
        private const byte CellLevelMask = 0x3F;
        private const float CellLevelStep = 0.05f;
        private const int WaterQuadTiles = 4;
        private const float WaterFadeDepth = -0.5f;
        private const float LampColorScale = 0.7f;
        private const float ObjectMargin = 48f;

        private static readonly Vector4 WaterColor = new Vector4(140f, 140f, 220f, 207f) / 255f;
        private static readonly Vector4 FadedWaterColor = new Vector4(1f, 1f, 1f, 0f);
        private static readonly Vector3 AmbientSkyColor = new Vector3(0.409f, 0.505f, 0.647f);
        private static readonly Vector3 AmbientHorizonColor = new Vector3(0.482f, 0.537f, 0.614f);
        private static readonly Vector3 AmbientGroundColor = new Vector3(0.424f, 0.404f, 0.383f);
        private static readonly Vector3 HoleColor = ToLinear(new Vector3(76f / 255f));

        private readonly MapFileReader _map;
        private readonly OutputPaths _content;
        private readonly SceneObjectTable _sceneObjects;
        private readonly MapChunk[] _chunks;
        private readonly Dictionary<int, MapImageTexture> _terrainTextures = new Dictionary<int, MapImageTexture>();
        private readonly MapImageTexture _maskAtlas;
        private readonly MapImageTexture _water;
        private readonly Vector3 _toSun;
        private readonly Vector3 _sunColor;
        private readonly SeaChunk _sea;

        private readonly ConcurrentDictionary<int, Lazy<MapImageModel>> _models =
            new ConcurrentDictionary<int, Lazy<MapImageModel>>();

        private readonly ConcurrentDictionary<string, Lazy<MapImageTexture>> _modelTextures =
            new ConcurrentDictionary<string, Lazy<MapImageTexture>>();

        public MapImageRenderer(OutputPaths content, MapFileReader map, MapEntry entry, TerrainTable terrains,
            SceneObjectTable sceneObjects)
        {
            _content = content;
            _map = map;
            _sceneObjects = sceneObjects;
            _chunks = new MapChunk[map.ChunkCountX * map.ChunkCountY];
            _maskAtlas = MapImageTexture.Load(content.At(MapTexturePaths.MaskAtlas));
            _water = MapImageTexture.Load(content.At(MapTexturePaths.GetWaterFramePath(0)), TextureSamples);
            _toSun = MeasureDirectionToSun(entry.LightDirection.X, entry.LightDirection.Y, entry.LightDirection.Z);
            _sunColor = new Vector3(entry.LightColor.R, entry.LightColor.G, entry.LightColor.B) / 255f;

            foreach (var id in map.TerrainIds)
            {
                if (terrains.TryGetById(id, out var terrain) && File.Exists(content.At(terrain.TexturePath)))
                {
                    _terrainTextures[id] = MapImageTexture.Load(content.At(terrain.TexturePath), TextureSamples);
                }
            }

            if (PartTiles % map.ChunkSize == 0 && map.ChunkSize % WaterQuadTiles == 0)
            {
                _sea = RenderSea();
            }
        }

        public int PartCountX => (_map.Width + PartTiles - 1) / PartTiles;

        public int PartCountY => (_map.Height + PartTiles - 1) / PartTiles;

        public bool HasChunks(int partX, int partY)
        {
            var chunksPerPart = (PartTiles + _map.ChunkSize - 1) / _map.ChunkSize;
            var firstX = partX * PartTiles / _map.ChunkSize;
            var firstY = partY * PartTiles / _map.ChunkSize;

            return Enumerable.Range(firstY, chunksPerPart).Any(chunkY =>
                Enumerable.Range(firstX, chunksPerPart).Any(chunkX => _map.HasChunk(chunkX, chunkY)));
        }

        public Image<Rgb24> Render(int partX, int partY)
        {
            var canvas = new Canvas(partX * PartTiles, partY * PartTiles);
            var placed = ListPlacedModels(canvas).ToList();

            DrawTerrain(canvas);

            foreach (var model in placed)
            {
                DrawModel(canvas, model, blended: false);
            }

            for (var i = 0; i < canvas.Colors.Length; i++)
            {
                canvas.OpaqueColors[i] = Vector3.Clamp(canvas.Colors[i], Vector3.Zero, Vector3.One);
            }

            var sorted = placed.OrderBy(model => model.Height).ToList();

            foreach (var model in sorted.Where(model => model.Height < 0f))
            {
                DrawModel(canvas, model, blended: true);
            }

            DrawWater(canvas);

            foreach (var model in sorted.Where(model => model.Height >= 0f))
            {
                DrawModel(canvas, model, blended: true);
            }

            return Resolve(canvas);
        }

        private static Vector3 MeasureDirectionToSun(float x, float y, float z)
        {
            var direction = new Vector3(x, z, y);

            return direction == Vector3.Zero || Vector3.Cross(direction, Vector3.UnitY) == Vector3.Zero
                ? Vector3.UnitZ
                : -Vector3.Normalize(direction);
        }

        private SeaChunk RenderSea()
        {
            for (var chunkY = 0; chunkY < _map.ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < _map.ChunkCountX; chunkX++)
                {
                    if (IsOpenSea(chunkX, chunkY))
                    {
                        return RenderSea(chunkX, chunkY);
                    }
                }
            }

            return null;
        }

        private SeaChunk RenderSea(int chunkX, int chunkY)
        {
            var size = _map.ChunkSize * SamplesPerMeter;
            var sea = new SeaChunk(new Vector3[size * size], new Vector3[size * size]);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2(chunkX * _map.ChunkSize, chunkY * _map.ChunkSize)
                                + (new Vector2(x + 0.5f, y + 0.5f) / SamplesPerMeter);
                    var i = (y * size) + x;

                    sea.Terrain[i] = TrySampleTerrain(point, out var sample)
                        ? ToLinear(sample.Texture * sample.TileColor)
                        : HoleColor;
                    sea.Water[i] = CoverWithWater(sea.Terrain[i], sea.Terrain[i], point);
                }
            }

            return sea;
        }

        private bool IsOpenSea(int chunkX, int chunkY)
        {
            for (var y = chunkY - 1; y <= chunkY + 1; y++)
            {
                for (var x = chunkX - 1; x <= chunkX + 1; x++)
                {
                    if (_map.HasChunk(x, y))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void DrawTerrain(Canvas canvas)
        {
            var lamps = ListLamps(canvas);
            var chunkSamples = _map.ChunkSize * SamplesPerMeter;
            var chunksPerPart = PartTiles / _map.ChunkSize;
            var openSea = new bool[chunksPerPart * chunksPerPart];

            for (var i = 0; _sea != null && i < openSea.Length; i++)
            {
                openSea[i] = IsOpenSea((canvas.OriginX / _map.ChunkSize) + (i % chunksPerPart),
                    (canvas.OriginY / _map.ChunkSize) + (i / chunksPerPart));
            }

            for (var y = 0; y < PartSamples; y++)
            {
                for (var x = 0; x < PartSamples; x++)
                {
                    var i = (y * PartSamples) + x;
                    var point = canvas.MapPointAt(x, y);

                    canvas.IsTerrain[i] = true;

                    if (_sea != null && openSea[((y / chunkSamples) * chunksPerPart) + (x / chunkSamples)])
                    {
                        canvas.IsSea[i] = true;
                        canvas.Colors[i] = _sea.Terrain[((y % chunkSamples) * chunkSamples) + (x % chunkSamples)];
                        canvas.Depths[i] = MapTile.Underwater.Height;

                        continue;
                    }

                    if (!TrySampleTerrain(point, out var sample))
                    {
                        canvas.Colors[i] = HoleColor;
                        canvas.Depths[i] = float.MinValue;

                        continue;
                    }

                    canvas.Colors[i] = LightTerrain(sample, new Vector3(point.X, sample.Height, point.Y), lamps);
                    canvas.Depths[i] = sample.Height;
                }
            }
        }

        private static Vector3 LightTerrain(TerrainSample sample, Vector3 position, List<Lamp> lamps)
        {
            var color = ToLinear(sample.Texture * sample.TileColor);
            var lit = AmbientSkyColor * sample.TileColor;

            foreach (var lamp in lamps)
            {
                var distance = Vector3.Distance(position, lamp.Position) / lamp.Range;

                if (distance >= 1f)
                {
                    continue;
                }

                var window = 1f - (distance * distance * distance * distance);
                var falloff = 1f - MathF.Sqrt(1f - MathF.Sqrt(window * window));

                color += ToLinear(sample.Texture * Vector3.Min(lit + (lamp.Color * falloff), Vector3.One))
                         - ToLinear(sample.Texture * lit);
            }

            return color;
        }

        private bool TrySampleTerrain(Vector2 point, out TerrainSample sample)
        {
            sample = default;

            var tileX = (int)MathF.Floor(point.X);
            var tileY = (int)MathF.Floor(point.Y);
            var tile = TileAt(tileX, tileY);
            Span<MapTileLayer> layers = [tile.Layer0, tile.Layer1, tile.Layer2, tile.Layer3];
            var ended = false;

            for (var i = 0; i < layers.Length; i++)
            {
                var painted = !ended && layers[i].TerrainId != 0 && layers[i].MaskIndex != 0;

                ended |= layers[i].TerrainId == 0;

                if (!painted)
                {
                    layers[i] = default;
                }
            }

            if (layers[0].TerrainId == 0 || !_terrainTextures.TryGetValue(layers[0].TerrainId, out var baseTexture))
            {
                return false;
            }

            var inTile = new Vector2(point.X - tileX, point.Y - tileY);
            var uv = (new Vector2(tileX % TilesPerTexture, tileY % TilesPerTexture) + inTile) / TilesPerTexture;
            var texture = baseTexture.Sample(uv).AsVector3();

            for (var i = 1; i < layers.Length; i++)
            {
                if (layers[i].TerrainId != 0 && _terrainTextures.TryGetValue(layers[i].TerrainId, out var detail))
                {
                    var mask = _maskAtlas.Sample(MeasureMaskUv(layers[i].MaskIndex, inTile)).W;

                    texture = Vector3.Lerp(texture, detail.Sample(uv).AsVector3(), mask);
                }
            }

            var weights = CornerWeights.At(inTile);
            var corner10 = TileAt(tileX + 1, tileY);
            var corner01 = TileAt(tileX, tileY + 1);
            var corner11 = TileAt(tileX + 1, tileY + 1);

            sample = new TerrainSample(texture,
                weights.Mix(ToColor(tile), ToColor(corner10), ToColor(corner01), ToColor(corner11)),
                weights.Mix(tile.Height, corner10.Height, corner01.Height, corner11.Height));

            return true;
        }

        private static Vector2 MeasureMaskUv(int index, Vector2 inTile)
        {
            var mask = Math.Max(index - 1, 0);
            var span = MaskSize - (2f * MaskInset);

            return new Vector2(((mask % MaskAtlasColumns) * MaskSize) + MaskInset,
                       ((mask / MaskAtlasColumns) * MaskSize) + MaskInset)
                   + (inTile * span);
        }

        private void DrawWater(Canvas canvas)
        {
            var chunkSamples = _map.ChunkSize * SamplesPerMeter;

            for (var y = 0; y < PartSamples; y++)
            {
                for (var x = 0; x < PartSamples; x++)
                {
                    var i = (y * PartSamples) + x;

                    if (canvas.Depths[i] >= 0f)
                    {
                        continue;
                    }

                    canvas.Colors[i] = canvas.IsSea[i] && canvas.IsTerrain[i]
                        ? _sea.Water[((y % chunkSamples) * chunkSamples) + (x % chunkSamples)]
                        : CoverWithWater(canvas.Colors[i], canvas.OpaqueColors[i], canvas.MapPointAt(x, y));
                }
            }
        }

        private Vector3 CoverWithWater(Vector3 color, Vector3 behind, Vector2 point)
        {
            var corner = new Vector2(MathF.Floor(point.X / WaterQuadTiles), MathF.Floor(point.Y / WaterQuadTiles))
                         * WaterQuadTiles;
            var cornerX = (int)corner.X;
            var cornerY = (int)corner.Y;
            var water = CornerWeights.At((point - corner) / WaterQuadTiles).Mix(
                WaterColorAt(cornerX, cornerY),
                WaterColorAt(cornerX + WaterQuadTiles, cornerY),
                WaterColorAt(cornerX, cornerY + WaterQuadTiles),
                WaterColorAt(cornerX + WaterQuadTiles, cornerY + WaterQuadTiles));

            if (water.W <= 0f)
            {
                return color;
            }

            var surface = _water.Sample(point / WaterQuadTiles).AsVector3() * water.AsVector3();

            return ToLinear(Vector3.Lerp(ToSrgb(behind), surface, water.W));
        }

        private Vector4 WaterColorAt(int tileX, int tileY)
        {
            return TileAt(tileX, tileY).Height > WaterFadeDepth ? FadedWaterColor : WaterColor;
        }

        private List<Lamp> ListLamps(Canvas canvas)
        {
            var lamps = new List<Lamp>();

            foreach (var placement in ListPlacementsNear(canvas))
            {
                if (!_sceneObjects.TryGetById(placement.Id, out var entry) || entry is not PointLightEntry light)
                {
                    continue;
                }

                var key = light.Animation is { Length: > 1 } keys ? keys[0] : null;
                var color = key?.Color ?? light.Color;

                lamps.Add(new Lamp(
                    new Vector3(placement.X, MeasureGroundHeight(placement.X, placement.Y), placement.Y),
                    new Vector3(color.R, color.G, color.B) / 255f * LampColorScale,
                    key?.Range ?? light.Range));
            }

            return lamps;
        }

        private IEnumerable<PlacedModel> ListPlacedModels(Canvas canvas)
        {
            foreach (var placement in ListPlacementsNear(canvas))
            {
                if (!_sceneObjects.TryGetById(placement.Id, out var entry) || entry.Kind != SceneObjectKind.Model
                    || string.IsNullOrEmpty(entry.ModelPath) || FindModel(entry) is not { } model)
                {
                    continue;
                }

                var height = MathF.Max(MeasureHeight(placement.X, placement.Y), 0f) + placement.HeightOffset;
                var transform = Matrix4x4.CreateRotationY((180f - placement.Yaw) * MathF.PI / 180f)
                                * Matrix4x4.CreateTranslation(placement.X, height, placement.Y);

                yield return new PlacedModel(model, transform, height);
            }
        }

        private IEnumerable<MapPlacement> ListPlacementsNear(Canvas canvas)
        {
            var firstX = (int)MathF.Floor((canvas.OriginX - ObjectMargin) / _map.ChunkSize);
            var lastX = (int)MathF.Floor((canvas.OriginX + PartTiles + ObjectMargin) / _map.ChunkSize);
            var firstY = (int)MathF.Floor((canvas.OriginY - ObjectMargin) / _map.ChunkSize);
            var lastY = (int)MathF.Floor((canvas.OriginY + PartTiles + ObjectMargin) / _map.ChunkSize);

            for (var chunkY = firstY; chunkY <= lastY; chunkY++)
            {
                for (var chunkX = firstX; chunkX <= lastX; chunkX++)
                {
                    foreach (var placement in ChunkAt(chunkX, chunkY)?.Placements ?? [])
                    {
                        if (placement.Kind == PlacementKind.Model)
                        {
                            yield return placement;
                        }
                    }
                }
            }
        }

        private MapImageModel FindModel(SceneObjectEntry entry)
        {
            var path = _content.At(entry.ModelPath);

            return _models.GetOrAdd(entry.Id, _ => new Lazy<MapImageModel>(() =>
                File.Exists(path) ? MapImageModel.Load(path, LoadModelTexture) : null)).Value;
        }

        private MapImageTexture LoadModelTexture(string path)
        {
            return _modelTextures.GetOrAdd(path, _ => new Lazy<MapImageTexture>(() => MapImageTexture.Load(path)))
                .Value;
        }

        private void DrawModel(Canvas canvas, PlacedModel placed, bool blended)
        {
            foreach (var mesh in placed.Model.Meshes)
            {
                if (mesh.State.Blended == blended)
                {
                    DrawMesh(canvas, mesh, placed.Transform);
                }
            }
        }

        private void DrawMesh(Canvas canvas, MapImageMesh mesh, Matrix4x4 transform)
        {
            var blend = SelectBlend(mesh.State);
            var positions = mesh.Positions.Select(position => Vector3.Transform(position, transform)).ToArray();
            var normalTransform = Matrix4x4.Invert(transform, out var inverse)
                ? Matrix4x4.Transpose(inverse)
                : transform;
            var normals = mesh.Normals
                ?.Select(normal => Vector3.Normalize(Vector3.TransformNormal(normal, normalTransform))).ToArray();
            var points = positions
                .Select(position => new Vector2(position.X - canvas.OriginX, position.Z - canvas.OriginY)
                                    * SamplesPerMeter)
                .ToArray();

            for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
            {
                var triangle = new Triangle(mesh.Indices[t], mesh.Indices[t + 1], mesh.Indices[t + 2]);
                var p0 = points[triangle.A];
                var p1 = points[triangle.B];
                var p2 = points[triangle.C];
                var area = MeasureEdge(p0, p1, p2);
                var isFrontFacing = area < 0f;

                if (MathF.Abs(area) < 1e-6f || (mesh.State.Cull == FaceCulling.Back && !isFrontFacing)
                                            || (mesh.State.Cull == FaceCulling.Front && isFrontFacing))
                {
                    continue;
                }

                var minX = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.X, MathF.Min(p1.X, p2.X))));
                var maxX = Math.Min(PartSamples - 1, (int)MathF.Ceiling(MathF.Max(p0.X, MathF.Max(p1.X, p2.X))));
                var minY = Math.Max(0, (int)MathF.Floor(MathF.Min(p0.Y, MathF.Min(p1.Y, p2.Y))));
                var maxY = Math.Min(PartSamples - 1, (int)MathF.Ceiling(MathF.Max(p0.Y, MathF.Max(p1.Y, p2.Y))));
                var level = SelectMipLevel(mesh, triangle, area);
                var faceNormal = Vector3.Normalize(Vector3.Cross(positions[triangle.B] - positions[triangle.A],
                    positions[triangle.C] - positions[triangle.A]));

                for (var y = minY; y <= maxY; y++)
                {
                    for (var x = minX; x <= maxX; x++)
                    {
                        var point = new Vector2(x + 0.5f, y + 0.5f);
                        var weights = new Vector3(MeasureEdge(p1, p2, point), MeasureEdge(p2, p0, point), 0f) / area;

                        weights.Z = 1f - weights.X - weights.Y;

                        if (weights.X < 0f || weights.Y < 0f || weights.Z < 0f)
                        {
                            continue;
                        }

                        var i = (y * PartSamples) + x;
                        var height = Interpolate(positions, triangle, weights).Y;

                        if (height <= canvas.Depths[i])
                        {
                            continue;
                        }

                        var albedo = Vector4.One;

                        if (mesh.Texture != null && mesh.Uvs != null)
                        {
                            albedo = mesh.Texture.Sample(
                                Vector2.Transform(Interpolate(mesh.Uvs, triangle, weights), mesh.UvTransform), level);
                        }

                        if (mesh.Colors != null)
                        {
                            albedo *= Interpolate(mesh.Colors, triangle, weights);
                        }

                        if (mesh.State.AlphaTest && albedo.W < mesh.State.Cutoff)
                        {
                            continue;
                        }

                        var normal = normals != null
                            ? Vector3.Normalize(Interpolate(normals, triangle, weights))
                            : faceNormal;

                        canvas.Colors[i] = Shade(canvas.Colors[i], canvas.OpaqueColors[i], albedo, mesh, blend, normal,
                            isFrontFacing);
                        canvas.IsTerrain[i] = false;

                        if (mesh.State.EffectiveZWrite)
                        {
                            canvas.Depths[i] = height;
                        }
                    }
                }
            }
        }

        private static int SelectMipLevel(MapImageMesh mesh, Triangle triangle, float area)
        {
            if (mesh.Texture == null || mesh.Uvs == null)
            {
                return 0;
            }

            var texels = MathF.Abs(MeasureEdge(mesh.Uvs[triangle.A], mesh.Uvs[triangle.B], mesh.Uvs[triangle.C]))
                         * mesh.Texture.Width * mesh.Texture.Height;

            var pixels = MathF.Abs(area) / (Supersample * Supersample);

            return (int)MathF.Max(0f, MathF.Floor(0.5f * MathF.Log2(texels / pixels)));
        }

        private Vector3 Shade(Vector3 destination, Vector3 opaque, Vector4 albedo, MapImageMesh mesh, Blend blend,
            Vector3 normal, bool isFrontFacing)
        {
            var rgb = albedo.AsVector3();
            var alpha = albedo.W * mesh.Opacity;
            var light = Vector3.One;

            if (blend.IsSourceOne)
            {
                alpha = 1f;
            }

            if (blend.IsSourceColor)
            {
                rgb *= rgb;
                alpha = 1f;
            }

            if (mesh.State.Lit)
            {
                var ambient = normal.Y > 0f
                    ? Vector3.Lerp(AmbientHorizonColor, AmbientSkyColor, normal.Y)
                    : Vector3.Lerp(AmbientHorizonColor, AmbientGroundColor, -normal.Y);
                var facing = isFrontFacing ? normal : -normal;

                light = Vector3.Min(ambient + (_sunColor * MathF.Max(Vector3.Dot(facing, _toSun), 0f)), Vector3.One);
            }

            if (blend.Mode == BlendMode.Add)
            {
                return destination + ToLinear(Vector3.Min(ToSrgb(opaque) + (rgb * alpha * light), Vector3.One))
                       - opaque;
            }

            var source = ToLinear(rgb) * ToLinear(light);

            return blend.Mode switch
            {
                BlendMode.Mix => Vector3.Lerp(destination, source, alpha),
                BlendMode.PremultAlpha => source + (destination * (1f - alpha)),
                BlendMode.Mul => destination * source,
                _ => source,
            };
        }

        private static Blend SelectBlend(RenderState state)
        {
            if (!state.Blended)
            {
                return new Blend(BlendMode.Opaque);
            }

            var source = state.EffectiveSrcBlend;
            var destination = state.EffectiveDstBlend;

            switch (source, destination)
            {
                case (BlendFactor.SrcAlpha, BlendFactor.OneMinusSrcAlpha):
                    return new Blend(BlendMode.Mix);
                case (BlendFactor.One, BlendFactor.OneMinusSrcAlpha):
                    return new Blend(BlendMode.PremultAlpha);
                case (BlendFactor.DstColor, BlendFactor.Zero):
                case (BlendFactor.Zero, BlendFactor.SrcColor):
                    return new Blend(BlendMode.Mul);
                case (BlendFactor.One, BlendFactor.Zero):
                    return new Blend(BlendMode.Mix, IsSourceOne: true);
            }

            if (destination != BlendFactor.One)
            {
                return new Blend(BlendMode.Mix);
            }

            return new Blend(BlendMode.Add, IsSourceOne: source == BlendFactor.One,
                IsSourceColor: source == BlendFactor.SrcColor);
        }

        private static Image<Rgb24> Resolve(Canvas canvas)
        {
            const int size = PartTiles * PixelsPerMeter;

            var image = new Image<Rgb24>(size, size);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sum = Vector3.Zero;

                    for (var sampleY = 0; sampleY < Supersample; sampleY++)
                    {
                        for (var sampleX = 0; sampleX < Supersample; sampleX++)
                        {
                            sum += canvas.Colors[((y * Supersample) + sampleY) * PartSamples
                                                 + (x * Supersample) + sampleX];
                        }
                    }

                    var color = (ToSrgb(Vector3.Clamp(sum / (Supersample * Supersample), Vector3.Zero, Vector3.One))
                                 * 255f) + new Vector3(0.5f);

                    image[x, y] = new Rgb24((byte)color.X, (byte)color.Y, (byte)color.Z);
                }
            }

            return image;
        }

        private float MeasureHeight(float x, float y)
        {
            var tileX = (int)MathF.Floor(x);
            var tileY = (int)MathF.Floor(y);

            return CornerWeights.At(new Vector2(x - tileX, y - tileY)).Mix(
                TileAt(tileX, tileY).Height, TileAt(tileX + 1, tileY).Height,
                TileAt(tileX, tileY + 1).Height, TileAt(tileX + 1, tileY + 1).Height);
        }

        private float MeasureGroundHeight(float x, float y)
        {
            var cellX = (int)(x * CellsPerTile);
            var cellY = (int)(y * CellsPerTile);

            if (cellX < 0 || cellY < 0 || !TryGetTile(cellX / CellsPerTile, cellY / CellsPerTile, out var tile))
            {
                return 0f;
            }

            var cell = cellX % 2 == 0
                ? (cellY % 2 == 0 ? tile.Cell00 : tile.Cell01)
                : (cellY % 2 == 0 ? tile.Cell10 : tile.Cell11);
            var height = (cell & CellLevelMask) * CellLevelStep;

            return (cell & CellSignBit) != 0 ? -height : height;
        }

        private MapTile TileAt(int x, int y)
        {
            return TryGetTile(x, y, out var tile) ? tile : MapTile.Underwater;
        }

        private bool TryGetTile(int x, int y, out MapTile tile)
        {
            tile = default;

            if (x < 0 || y < 0 || x >= _map.Width || y >= _map.Height
                || ChunkAt(x / _map.ChunkSize, y / _map.ChunkSize) is not { } chunk)
            {
                return false;
            }

            tile = chunk.Tiles[((y % _map.ChunkSize) * _map.ChunkSize) + (x % _map.ChunkSize)];

            return true;
        }

        private MapChunk ChunkAt(int chunkX, int chunkY)
        {
            if (!_map.HasChunk(chunkX, chunkY))
            {
                return null;
            }

            var index = (chunkY * _map.ChunkCountX) + chunkX;

            return _chunks[index] ??= _map.ReadChunk(chunkX, chunkY);
        }

        private static Vector3 ToColor(MapTile tile)
        {
            return new Vector3(tile.ColorR, tile.ColorG, tile.ColorB) / 255f;
        }

        private static float MeasureEdge(Vector2 a, Vector2 b, Vector2 c)
        {
            return ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
        }

        private static Vector2 Interpolate(Vector2[] values, Triangle triangle, Vector3 weights)
        {
            return (values[triangle.A] * weights.X) + (values[triangle.B] * weights.Y)
                                                    + (values[triangle.C] * weights.Z);
        }

        private static Vector3 Interpolate(Vector3[] values, Triangle triangle, Vector3 weights)
        {
            return (values[triangle.A] * weights.X) + (values[triangle.B] * weights.Y)
                                                    + (values[triangle.C] * weights.Z);
        }

        private static Vector4 Interpolate(Vector4[] values, Triangle triangle, Vector3 weights)
        {
            return (values[triangle.A] * weights.X) + (values[triangle.B] * weights.Y)
                                                    + (values[triangle.C] * weights.Z);
        }

        private static Vector3 ToLinear(Vector3 color)
        {
            return new Vector3(ToLinear(color.X), ToLinear(color.Y), ToLinear(color.Z));
        }

        private static float ToLinear(float value)
        {
            return value < 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
        }

        private static Vector3 ToSrgb(Vector3 color)
        {
            return new Vector3(ToSrgb(color.X), ToSrgb(color.Y), ToSrgb(color.Z));
        }

        private static float ToSrgb(float value)
        {
            return value < 0.0031308f ? value * 12.92f : (1.055f * MathF.Pow(value, 1f / 2.4f)) - 0.055f;
        }

        private enum BlendMode
        {
            Opaque,
            Mix,
            PremultAlpha,
            Mul,
            Add,
        }

        private record Blend(BlendMode Mode, bool IsSourceOne = false, bool IsSourceColor = false);

        private record Lamp(Vector3 Position, Vector3 Color, float Range);

        private record PlacedModel(MapImageModel Model, Matrix4x4 Transform, float Height);

        private record SeaChunk(Vector3[] Terrain, Vector3[] Water);

        private readonly record struct TerrainSample(Vector3 Texture, Vector3 TileColor, float Height);

        private readonly record struct Triangle(int A, int B, int C);

        private readonly record struct CornerWeights(float W00, float W10, float W01, float W11)
        {
            public static CornerWeights At(Vector2 inQuad)
            {
                return inQuad.X + inQuad.Y <= 1f
                    ? new CornerWeights(1f - inQuad.X - inQuad.Y, inQuad.X, inQuad.Y, 0f)
                    : new CornerWeights(0f, 1f - inQuad.Y, 1f - inQuad.X, inQuad.X + inQuad.Y - 1f);
            }

            public float Mix(float c00, float c10, float c01, float c11)
            {
                return (c00 * W00) + (c10 * W10) + (c01 * W01) + (c11 * W11);
            }

            public Vector3 Mix(Vector3 c00, Vector3 c10, Vector3 c01, Vector3 c11)
            {
                return (c00 * W00) + (c10 * W10) + (c01 * W01) + (c11 * W11);
            }

            public Vector4 Mix(Vector4 c00, Vector4 c10, Vector4 c01, Vector4 c11)
            {
                return (c00 * W00) + (c10 * W10) + (c01 * W01) + (c11 * W11);
            }
        }

        private class Canvas(int originX, int originY)
        {
            public int OriginX { get; } = originX;

            public int OriginY { get; } = originY;

            public Vector3[] Colors { get; } = new Vector3[PartSamples * PartSamples];

            public Vector3[] OpaqueColors { get; } = new Vector3[PartSamples * PartSamples];

            public float[] Depths { get; } = new float[PartSamples * PartSamples];

            public bool[] IsTerrain { get; } = new bool[PartSamples * PartSamples];

            public bool[] IsSea { get; } = new bool[PartSamples * PartSamples];

            public Vector2 MapPointAt(int x, int y)
            {
                return new Vector2(OriginX, OriginY) + (new Vector2(x + 0.5f, y + 0.5f) / SamplesPerMeter);
            }
        }
    }
}
