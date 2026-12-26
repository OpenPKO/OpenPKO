using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Assets.Models.Extras;
using OpenPKO.Contracts.Assets.Models.Materials;
using OpenPKO.Conversion.Gltf;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    public class MapImageMesh
    {
        public Vector3[] Positions { get; init; }

        public Vector3[] Normals { get; init; }

        public Vector2[] Uvs { get; init; }

        public Vector4[] Colors { get; init; }

        public int[] Indices { get; init; }

        public MapImageTexture Texture { get; init; }

        public RenderState State { get; init; } = new RenderState();

        public float Opacity { get; init; } = 1f;

        public Matrix3x2 UvTransform { get; init; } = Matrix3x2.Identity;
    }

    public class MapImageModel
    {
        private const int TriangleMode = 4;

        private readonly List<MapImageMesh> _meshes = new List<MapImageMesh>();

        private readonly string _folder;

        private readonly GltfDocument _document;

        private readonly GltfData _data;

        private readonly Func<string, MapImageTexture> _loadTexture;

        private MapImageModel(string path, Func<string, MapImageTexture> loadTexture)
        {
            using var stream = File.OpenRead(path);
            var file = GltfReader.Read(stream);

            _folder = Path.GetDirectoryName(path);
            _document = file.Document;
            _data = new GltfData(file);
            _loadTexture = loadTexture;
        }

        public IReadOnlyList<MapImageMesh> Meshes => _meshes;

        public static MapImageModel Load(string path, Func<string, MapImageTexture> loadTexture)
        {
            var model = new MapImageModel(path, loadTexture);
            var scene = model._document.Scenes[model._document.Scene ?? 0];

            foreach (var root in scene.Nodes)
            {
                model.AddNode(root, Matrix4x4.Identity);
            }

            return model;
        }

        private void AddNode(int index, Matrix4x4 parent)
        {
            var node = _document.Nodes[index];

            if (node.Name != null && (Naming.IsHelper(node.Name) || Naming.IsLitShell(node.Name)))
            {
                return;
            }

            var world = ReadLocalTransform(node) * parent;

            if (node.Mesh != null)
            {
                foreach (var primitive in _document.Meshes[node.Mesh.Value].Primitives
                             .Where(primitive => (primitive.Mode ?? TriangleMode) == TriangleMode
                                                 && primitive.Attributes.ContainsKey("POSITION")))
                {
                    _meshes.Add(ReadMesh(primitive, node.Skin != null ? Matrix4x4.Identity : world));
                }
            }

            foreach (var child in node.Children ?? [])
            {
                AddNode(child, world);
            }
        }

        private static Matrix4x4 ReadLocalTransform(GltfNode node)
        {
            if (node.Matrix is { } matrix)
            {
                return new Matrix4x4(matrix[0], matrix[1], matrix[2], matrix[3], matrix[4], matrix[5], matrix[6],
                    matrix[7], matrix[8], matrix[9], matrix[10], matrix[11], matrix[12], matrix[13], matrix[14],
                    matrix[15]);
            }

            var scale = node.Scale is { } scales ? new Vector3(scales[0], scales[1], scales[2]) : Vector3.One;
            var rotation = node.Rotation is { } quaternion
                ? new Quaternion(quaternion[0], quaternion[1], quaternion[2], quaternion[3])
                : Quaternion.Identity;
            var translation = node.Translation is { } offsets
                ? new Vector3(offsets[0], offsets[1], offsets[2])
                : Vector3.Zero;

            return Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(rotation)
                                               * Matrix4x4.CreateTranslation(translation);
        }

        private MapImageMesh ReadMesh(GltfPrimitive primitive, Matrix4x4 transform)
        {
            var material = primitive.Material is { } materialIndex ? _document.Materials[materialIndex] : null;
            var extras = ReadExtras(material);
            var positions = ReadVectors3(primitive, "POSITION");
            var state = ReadState(material, extras);
            var normalTransform = Matrix4x4.Invert(transform, out var inverse)
                ? Matrix4x4.Transpose(inverse)
                : transform;

            return new MapImageMesh
            {
                Positions = positions.Select(position => Vector3.Transform(position, transform)).ToArray(),
                Normals = ReadVectors3(primitive, "NORMAL")
                    ?.Select(normal => Vector3.Normalize(Vector3.TransformNormal(normal, normalTransform))).ToArray(),
                Uvs = primitive.Attributes.TryGetValue("TEXCOORD_0", out var uv)
                    ? _data.ReadFloats(uv).Chunk(2).Select(value => new Vector2(value[0], value[1])).ToArray()
                    : null,
                Colors = primitive.Attributes.TryGetValue("COLOR_0", out var color) ? ReadColors(color) : null,
                Indices = primitive.Indices is { } indices
                    ? _data.ReadInts(indices)
                    : Enumerable.Range(0, positions.Length).ToArray(),
                Texture = ReadTexture(material),
                State = state,
                Opacity = extras?.OpacityAnimation?.Values is [var first, ..] ? first : state.Opacity,
                UvTransform = extras?.UvAnimation?.Frames is [{ } frame, ..]
                    ? new Matrix3x2(frame[0], frame[1], frame[2], frame[3], frame[4], frame[5])
                    : Matrix3x2.Identity,
            };
        }

        private Vector3[] ReadVectors3(GltfPrimitive primitive, string attribute)
        {
            return primitive.Attributes.TryGetValue(attribute, out var accessor)
                ? _data.ReadFloats(accessor).Chunk(3).Select(value => new Vector3(value[0], value[1], value[2]))
                    .ToArray()
                : null;
        }

        private Vector4[] ReadColors(int accessor)
        {
            var components = GltfData.ComponentCount(_document.Accessors[accessor].Type);

            return _data.ReadFloats(accessor).Chunk(components)
                .Select(value => new Vector4(value[0], value[1], value[2], components == 4 ? value[3] : 1f))
                .ToArray();
        }

        private MapImageTexture ReadTexture(GltfMaterial material)
        {
            if (material?.PbrMetallicRoughness?.BaseColorTexture is not { } info
                || _document.Images[_document.Textures[info.Index].Source ?? 0].Uri is not { } uri)
            {
                return null;
            }

            var path = Path.GetFullPath(Path.Combine(_folder, Uri.UnescapeDataString(uri)));

            return File.Exists(path) ? _loadTexture(path) : null;
        }

        private static MaterialExtras ReadExtras(GltfMaterial material)
        {
            return material?.Extras is JObject payload && MaterialExtras.TryRead(payload, out var extras)
                ? extras
                : null;
        }

        private static RenderState ReadState(GltfMaterial material, MaterialExtras extras)
        {
            var state = new RenderState();

            if (material == null)
            {
                return state;
            }

            if (material.DoubleSided)
            {
                state.Cull = FaceCulling.None;
            }

            switch (material.AlphaMode)
            {
                case "MASK":
                    state.AlphaTest = true;
                    state.Cutoff = material.AlphaCutoff ?? 0.5f;

                    break;
                case "BLEND":
                    state.SrcBlend = BlendFactor.SrcAlpha;
                    state.DstBlend = BlendFactor.OneMinusSrcAlpha;
                    state.BlendEnabled = true;
                    state.ZWrite = false;

                    break;
            }

            if (material.PbrMetallicRoughness?.BaseColorFactor is { Length: 4 } factor)
            {
                state.Opacity = factor[3];
            }

            extras?.Refine(state);

            return state;
        }
    }
}
