using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Newtonsoft.Json.Linq;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Logging;
using FileAccess = Godot.FileAccess;

namespace OpenPKO.Client.Rendering.Models.Cache;

public class ModelCache
{
    public const string SkinsMeta = "gltf_skins";

    private const string ScenesFolder = "scenes";

    private const string TexturesFolder = "textures";

    private const string ShadersFolder = "shaders";

    private const string BakesFolder = "bakes";

    private const int BakeFormat = 1;

    private const int HashLength = 32;

    private const uint GlbMagic = 0x46546C67;

    private const uint JsonChunkType = 0x4E4F534A;

    private static readonly string[] SavedClasses =
    [
        nameof(PackedScene), nameof(MissingResource), nameof(Skin), nameof(AnimationLibrary), nameof(Animation),
        nameof(Image), nameof(Node3D), nameof(MeshInstance3D), nameof(AnimationPlayer), nameof(Skeleton3D),
        nameof(BoneAttachment3D), nameof(ArrayMesh), nameof(ShaderMaterial), nameof(ImageTexture), nameof(Shader),
        nameof(StandardMaterial3D)
    ];

    private const int VersionIdLength = 8;

    private readonly string _globalFolder;

    private readonly ConcurrentDictionary<string, byte> _written = new ConcurrentDictionary<string, byte>();

    private readonly ConcurrentDictionary<string, byte[]> _fileHashes = new ConcurrentDictionary<string, byte[]>();

    public ModelCache(string root)
    {
        var versionId = CreateVersionId();

        root = root.TrimEnd('/');

        Folder = $"{root}/{versionId}";

        _globalFolder = ProjectSettings.GlobalizePath(Folder);

        foreach (var name in SavedClasses)
        {
            ClassDB.ClassGetPropertyDefaultValue(name, Resource.PropertyName.ResourceName);
        }

        foreach (var kind in new[] { ScenesFolder, TexturesFolder, ShadersFolder, BakesFolder })
        {
            Directory.CreateDirectory(Path.Combine(_globalFolder, kind));
        }

        var globalRoot = ProjectSettings.GlobalizePath(root);

        Task.Run(() => DeleteOldCacheFolders(globalRoot, versionId));
    }

    public string Folder { get; }

    public string ResolveScenePath(string file, string variant)
    {
        return $"{Folder}/{ScenesFolder}/{Hash(ListReferencedFiles(file).Prepend(file), variant)}.scn";
    }

    public string ResolveBakePath(IEnumerable<string> files, string description)
    {
        return $"{Folder}/{BakesFolder}/{Hash(files, description)}.bin";
    }

    public static bool Contains(string path)
    {
        return FileAccess.FileExists(path);
    }

    public Task SaveScene(string path, PackedScene scene, IReadOnlyDictionary<ArrayMesh, ImporterMesh> meshes,
        IReadOnlyDictionary<Texture2D, Image> images, bool isRepair)
    {
        if (!_written.TryAdd(path, 0))
        {
            return Task.CompletedTask;
        }

        var materials = ReadMaterials(meshes.Keys);

        foreach (var shader in materials.Values.Select(values => values.Shader).OfType<Shader>().Distinct())
        {
            if (!SaveShader(shader, isRepair))
            {
                Log.Warning($"{path} is not saved to the model cache: a shader is not a model variant");

                return Task.CompletedTask;
            }
        }

        return Task.Run(() =>
        {
            try
            {
                new SceneSave(this, scene, meshes, images, materials).Write(path, isRepair);
            }
            catch (Exception exception)
            {
                Log.Warning($"{path} is not saved to the model cache: {exception.Message}");
            }
        });
    }

    public RigFrames? ReadFrames(string path)
    {
        if (!Contains(path))
        {
            return null;
        }

        try
        {
            using var reader = new BinaryReader(File.OpenRead(ToGlobal(path)));

            if (reader.ReadInt32() != BakeFormat)
            {
                throw new InvalidDataException($"the format is not {BakeFormat}");
            }

            var width = reader.ReadInt32();
            var height = reader.ReadInt32();
            var texels = MemoryMarshal.Cast<byte, Half>(reader.ReadBytes(reader.ReadInt32())).ToArray();
            var clips = new Dictionary<string, BakedClip>();
            var dummies = new Dictionary<uint, BakedDummy>();

            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                clips[reader.ReadString()] = new BakedClip(reader.ReadInt32(), reader.ReadInt32(), reader.ReadSingle());
            }

            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var id = reader.ReadUInt32();
                var bind = reader.ReadInt32();
                var boneOffset = ReadTransform(reader);
                var bindOffset = ReadTransform(reader);
                var rows = new Transform3D[reader.ReadInt32()];

                for (var row = 0; row < rows.Length; row++)
                {
                    rows[row] = ReadTransform(reader);
                }

                dummies[id] = new BakedDummy(bind, boneOffset, bindOffset, rows);
            }

            if (texels.Length != width * height * 4)
            {
                throw new InvalidDataException($"{texels.Length} texels do not fill {width}x{height}");
            }

            return new RigFrames(width, height, texels, clips, dummies, ReadAabb(reader), ReadAabb(reader));
        }
        catch (Exception exception)
        {
            Log.Warning($"the bake file {path} did not load, the rig bakes again: {exception.Message}");

            return null;
        }
    }

    public void WriteFrames(string path, RigFrames frames)
    {
        try
        {
            WriteFile(path, file =>
            {
                using var writer = new BinaryWriter(File.Create(file));
                var texels = MemoryMarshal.AsBytes(frames.Texels.AsSpan());

                writer.Write(BakeFormat);
                writer.Write(frames.Width);
                writer.Write(frames.Height);
                writer.Write(texels.Length);
                writer.Write(texels);
                writer.Write(frames.Clips.Count);

                foreach (var (name, clip) in frames.Clips)
                {
                    writer.Write(name);
                    writer.Write(clip.FirstRow);
                    writer.Write(clip.FrameCount);
                    writer.Write(clip.Length);
                }

                writer.Write(frames.Dummies.Count);

                foreach (var (id, dummy) in frames.Dummies)
                {
                    writer.Write(id);
                    writer.Write(dummy.Bind);
                    WriteTransform(writer, dummy.BoneOffset);
                    WriteTransform(writer, dummy.BindOffset);
                    writer.Write(dummy.Rows.Length);

                    foreach (var row in dummy.Rows)
                    {
                        WriteTransform(writer, row);
                    }
                }

                WriteAabb(writer, frames.RestBounds);
                WriteAabb(writer, frames.Bounds);
            });
        }
        catch (Exception exception)
        {
            Log.Warning($"the bake file {path} is not saved to the model cache: {exception.Message}");
        }
    }

    private static string CreateVersionId()
    {
        var key = string.Join('|', typeof(ModelCache).Assembly.ManifestModule.ModuleVersionId,
            Engine.GetVersionInfo()["string"].AsString());

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..VersionIdLength].ToLowerInvariant();
    }

    private static void DeleteOldCacheFolders(string root, string currentVersionId)
    {
        try
        {
            foreach (var folder in Directory.GetDirectories(root))
            {
                if (Path.GetFileName(folder) != currentVersionId)
                {
                    DeleteFolder(folder);
                }
            }
        }
        catch (Exception exception)
        {
            Log.Warning($"the model cache of other versions in {root} is not deleted: {exception.Message}");
        }
    }

    private static void DeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception exception)
        {
            Log.Warning($"the model cache of another version in {folder} is not deleted: {exception.Message}");
        }
    }

    private static void WriteTransform(BinaryWriter writer, Transform3D transform)
    {
        WriteVector(writer, transform.Basis.X);
        WriteVector(writer, transform.Basis.Y);
        WriteVector(writer, transform.Basis.Z);
        WriteVector(writer, transform.Origin);
    }

    private static Transform3D ReadTransform(BinaryReader reader)
    {
        return new Transform3D(ReadVector(reader), ReadVector(reader), ReadVector(reader), ReadVector(reader));
    }

    private static void WriteAabb(BinaryWriter writer, Aabb aabb)
    {
        WriteVector(writer, aabb.Position);
        WriteVector(writer, aabb.Size);
    }

    private static Aabb ReadAabb(BinaryReader reader)
    {
        return new Aabb(ReadVector(reader), ReadVector(reader));
    }

    private static void WriteVector(BinaryWriter writer, Vector3 vector)
    {
        writer.Write(vector.X);
        writer.Write(vector.Y);
        writer.Write(vector.Z);
    }

    private static Vector3 ReadVector(BinaryReader reader)
    {
        return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }

    private string Hash(IEnumerable<string> files, string description)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        foreach (var file in files)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFileName(file)));
            hash.AppendData(HashFile(file));
        }

        hash.AppendData(Encoding.UTF8.GetBytes(description));

        return Convert.ToHexString(hash.GetCurrentHash())[..HashLength];
    }

    private byte[] HashFile(string file)
    {
        var info = new FileInfo(file);

        if (!info.Exists)
        {
            return [];
        }

        return _fileHashes.GetOrAdd($"{info.FullName}|{info.Length}|{info.LastWriteTimeUtc.Ticks}",
            _ => SHA256.HashData(File.ReadAllBytes(file)));
    }

    private static IEnumerable<string> ListReferencedFiles(string file)
    {
        using var reader = new BinaryReader(File.OpenRead(file));

        if (reader.BaseStream.Length < 20 || reader.ReadUInt32() != GlbMagic)
        {
            return [];
        }

        reader.ReadUInt64();

        var length = reader.ReadInt32();

        if (reader.ReadUInt32() != JsonChunkType)
        {
            return [];
        }

        var json = JObject.Parse(Encoding.UTF8.GetString(reader.ReadBytes(length)));
        var folder = Path.GetDirectoryName(file)!;

        return new[] { json["images"], json["buffers"] }
            .OfType<JArray>()
            .SelectMany(entries => entries.OfType<JObject>())
            .Select(entry => entry.Value<string>("uri"))
            .OfType<string>()
            .Where(uri => !uri.StartsWith("data:"))
            .Select(uri => Path.GetFullPath(Path.Combine(folder, Uri.UnescapeDataString(uri))))
            .ToList();
    }

    private string Hash(ReadOnlySpan<byte> data, string description)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        hash.AppendData(data);
        hash.AppendData(Encoding.UTF8.GetBytes(description));

        return Convert.ToHexString(hash.GetCurrentHash())[..HashLength];
    }

    private string ToGlobal(string path)
    {
        return _globalFolder + path[Folder.Length..];
    }

    private void WriteFile(string path, Action<string> write)
    {
        var global = ToGlobal(path);
        var temporary = Path.ChangeExtension(global, $"{Guid.NewGuid():N}{Path.GetExtension(global)}");

        try
        {
            write(temporary);
            File.Move(temporary, global, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private void WriteResource(Resource resource, string path)
    {
        WriteFile(path, file =>
        {
            var error = ResourceSaver.Save(resource, file, ResourceSaver.SaverFlags.Compress);

            if (error != Error.Ok)
            {
                throw new IOException($"the save of {path} failed: {error}");
            }
        });
    }

    private static MissingResource CreateProxy(string className)
    {
        return new MissingResource { OriginalClass = className, RecordingProperties = true };
    }

    private void SaveTexture(Texture2D texture, Image image, bool isRepair)
    {
        if (!string.IsNullOrEmpty(texture.ResourcePath))
        {
            return;
        }

        var path = $"{Folder}/{TexturesFolder}/"
                   + $"{Hash(image.GetData(), $"{image.GetWidth()}x{image.GetHeight()}:{image.GetFormat()}:{image.HasMipmaps()}")}.res";

        if (_written.TryAdd(path, 0) && (isRepair || !Contains(path)))
        {
            var proxy = CreateProxy(nameof(ImageTexture));

            proxy.Set(SceneSave.ImageProperty, image);
            WriteResource(proxy, path);
        }

        texture.SetPathCache(path);
    }

    private bool SaveShader(Shader shader, bool isRepair)
    {
        var code = shader.Code;
        var path = $"{Folder}/{ShadersFolder}/{Hash(Encoding.UTF8.GetBytes(code), nameof(Shader))}.res";

        if (shader.ResourcePath == path && !isRepair)
        {
            return true;
        }

        var proxy = CreateProxy(nameof(Shader));

        if (!ModelShaderBuilder.DescribeVariant(shader, proxy))
        {
            return false;
        }

        if (_written.TryAdd(path, 0) && (isRepair || !Contains(path)))
        {
            proxy.Set(Shader.PropertyName.Code, code);
            WriteResource(proxy, path);
        }

        if (shader.ResourcePath != path)
        {
            shader.TakeOverPath(path);
        }

        return true;
    }

    private static Dictionary<ShaderMaterial, MaterialValues> ReadMaterials(IEnumerable<ArrayMesh> meshes)
    {
        var materials = new Dictionary<ShaderMaterial, MaterialValues>();

        foreach (var mesh in meshes)
        {
            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if (mesh.SurfaceGetMaterial(surface) is not ShaderMaterial material || materials.ContainsKey(material))
                {
                    continue;
                }

                var parameters = new Godot.Collections.Dictionary();
                var meta = new Godot.Collections.Dictionary();

                foreach (var parameter in ModelShaderBuilder.MaterialParameters)
                {
                    parameters[parameter] = material.GetShaderParameter(parameter);
                }

                foreach (var name in material.GetMetaList())
                {
                    meta[name] = material.GetMeta(name);
                }

                materials[material] = new MaterialValues(material.Shader, parameters, meta);
            }
        }

        return materials;
    }

    private class UncachedModelException(string message) : Exception(message);

    private record MaterialValues(
        Shader? Shader,
        Godot.Collections.Dictionary Parameters,
        Godot.Collections.Dictionary Meta);

    private record SavedMesh(ArrayMesh Mesh, ImporterMesh Source, MissingResource Proxy, Variant[] Materials);

    private class SceneSave
    {
        private static readonly StringName SurfacesProperty = "_surfaces";

        public static readonly StringName ImageProperty = "image";

        private readonly ModelCache _cache;

        private readonly PackedScene _scene;

        private readonly IReadOnlyDictionary<ArrayMesh, ImporterMesh> _sources;

        private readonly IReadOnlyDictionary<Texture2D, Image> _images;

        private readonly IReadOnlyDictionary<ShaderMaterial, MaterialValues> _materials;

        private readonly Dictionary<GodotObject, Variant> _converted = new Dictionary<GodotObject, Variant>();

        private readonly List<SavedMesh> _meshes = [];

        private readonly Dictionary<Texture2D, Image> _textures = new Dictionary<Texture2D, Image>();

        public SceneSave(ModelCache cache, PackedScene scene, IReadOnlyDictionary<ArrayMesh, ImporterMesh> sources,
            IReadOnlyDictionary<Texture2D, Image> images, IReadOnlyDictionary<ShaderMaterial, MaterialValues> materials)
        {
            _cache = cache;
            _sources = sources;
            _images = images;
            _materials = materials;
            _scene = ConvertScene(scene);
        }

        public void Write(string path, bool isRepair)
        {
            foreach (var saved in _meshes)
            {
                saved.Proxy.Set(SurfacesProperty, CreateSurfaces(saved));
            }

            foreach (var (texture, image) in _textures)
            {
                _cache.SaveTexture(texture, image, isRepair);
            }

            _cache.WriteResource(_scene, path);
        }

        private PackedScene ConvertScene(PackedScene scene)
        {
            var bundled = scene.Get(PackedScene.PropertyName._Bundled).AsGodotDictionary().Duplicate();
            var variants = new Godot.Collections.Array();

            foreach (var variant in bundled["variants"].AsGodotArray())
            {
                variants.Add(Convert(variant));
            }

            bundled["variants"] = variants;

            var converted = new PackedScene();

            converted.Set(PackedScene.PropertyName._Bundled, bundled);

            return converted;
        }

        private static Godot.Collections.Array CreateSurfaces(SavedMesh saved)
        {
            var surfaces = new Godot.Collections.Array();

            for (var surface = 0; surface < saved.Source.GetSurfaceCount(); surface++)
            {
                var data = SurfaceData.CreateFromArrays(saved.Source.GetSurfacePrimitiveType(surface),
                               saved.Source.GetSurfaceArrays(surface),
                               (Mesh.ArrayFormat)saved.Source.GetSurfaceFormat(surface))
                           ?? throw new UncachedModelException($"surface {surface} of {saved.Mesh.ResourceName} "
                                                               + "has a format that the cache does not pack");

                if (saved.Materials[surface].VariantType != Variant.Type.Nil)
                {
                    data["material"] = saved.Materials[surface];
                }

                if (saved.Mesh.SurfaceGetName(surface) is { Length: > 0 } name)
                {
                    data["name"] = name;
                }

                surfaces.Add(data);
            }

            return surfaces;
        }

        private Variant Convert(Variant value)
        {
            switch (value.VariantType)
            {
                case Variant.Type.Object when value.AsGodotObject() is { } instance:
                    if (!_converted.TryGetValue(instance, out var converted))
                    {
                        converted = ConvertObject(instance);
                        _converted[instance] = converted;
                    }

                    return converted;
                case Variant.Type.Array:
                    return ConvertArray(value.AsGodotArray());
                case Variant.Type.Dictionary:
                    return ConvertDictionary(value.AsGodotDictionary());
                default:
                    return value;
            }
        }

        private Variant ConvertArray(Godot.Collections.Array array)
        {
            var converted = new Godot.Collections.Array();

            foreach (var item in array)
            {
                converted.Add(Convert(item));
            }

            return array.RecursiveEqual(converted) ? array : converted;
        }

        private Variant ConvertDictionary(Godot.Collections.Dictionary dictionary)
        {
            var converted = new Godot.Collections.Dictionary();

            foreach (var (key, item) in dictionary)
            {
                converted[Convert(key)] = Convert(item);
            }

            return dictionary.RecursiveEqual(converted) ? dictionary : converted;
        }

        private Variant ConvertObject(GodotObject instance)
        {
            switch (instance)
            {
                case ArrayMesh mesh:
                    return ConvertMesh(mesh);
                case ShaderMaterial material:
                    return ConvertMaterial(material);
                case PackedScene scene:
                    return ConvertScene(scene);
                case Texture2D texture when _images.TryGetValue(texture, out var image):
                    _textures[texture] = image;

                    return texture;
                case Skin:
                case StandardMaterial3D { AlbedoTexture: null }:
                    return instance;
                case AnimationLibrary library:
                    foreach (var name in library.GetAnimationList())
                    {
                        ConvertAnimation(library.GetAnimation(name));
                    }

                    return instance;
                case Animation animation:
                    ConvertAnimation(animation);

                    return instance;
                default:
                    throw new UncachedModelException($"it holds a {instance.GetClass()}");
            }
        }

        private void ConvertAnimation(Animation animation)
        {
            for (var track = 0; track < animation.GetTrackCount(); track++)
            {
                if (animation.TrackGetType(track) != Animation.TrackType.Value)
                {
                    continue;
                }

                for (var key = 0; key < animation.TrackGetKeyCount(track); key++)
                {
                    var value = animation.TrackGetKeyValue(track, key);

                    if (value.VariantType == Variant.Type.Object && value.AsGodotObject() is { } instance
                                                                 && Convert(value).AsGodotObject() != instance)
                    {
                        throw new UncachedModelException($"an animation key holds a {instance.GetClass()}");
                    }
                }
            }
        }

        private Variant ConvertMesh(ArrayMesh mesh)
        {
            if (!_sources.TryGetValue(mesh, out var source))
            {
                throw new UncachedModelException($"the mesh {mesh.ResourceName} has no glTF source");
            }

            if (source.GetBlendShapeCount() > 0)
            {
                throw new UncachedModelException($"the mesh {mesh.ResourceName} has blend shapes");
            }

            if (source.GetSurfaceCount() != mesh.GetSurfaceCount())
            {
                throw new UncachedModelException($"the mesh {mesh.ResourceName} has another surface count");
            }

            var materials = new Variant[mesh.GetSurfaceCount()];

            for (var surface = 0; surface < materials.Length; surface++)
            {
                if (source.GetSurfaceLodCount(surface) > 0)
                {
                    throw new UncachedModelException($"the mesh {mesh.ResourceName} has levels of detail");
                }

                materials[surface] = mesh.SurfaceGetMaterial(surface) is { } material ? Convert(material) : default;
            }

            var proxy = CreateProxy(nameof(ArrayMesh));

            proxy.ResourceName = mesh.ResourceName;
            _meshes.Add(new SavedMesh(mesh, source, proxy, materials));

            return proxy;
        }

        private Variant ConvertMaterial(ShaderMaterial material)
        {
            if (!_materials.TryGetValue(material, out var values))
            {
                throw new UncachedModelException($"the material {material.ResourceName} is not on a mesh surface");
            }

            if (values.Shader is not { } shader)
            {
                throw new UncachedModelException($"the material {material.ResourceName} has no shader");
            }

            var proxy = CreateProxy(nameof(ShaderMaterial));

            proxy.ResourceName = material.ResourceName;
            proxy.Set(ShaderMaterial.PropertyName.Shader, shader);

            foreach (var (parameter, value) in values.Parameters)
            {
                if (value.VariantType != Variant.Type.Nil)
                {
                    proxy.Set($"shader_parameter/{parameter}", Convert(value));
                }
            }

            foreach (var (name, value) in values.Meta)
            {
                proxy.SetMeta(name.AsStringName(), value);
            }

            return proxy;
        }
    }
}
