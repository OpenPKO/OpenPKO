using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using Godot.Collections;
using Newtonsoft.Json.Linq;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Contracts.Assets.Models.Extras;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models.Gltf;

[Tool]
public partial class TopMaterialExtension : GltfDocumentExtension
{
    public const string MaterialIndexMeta = "gltf_material_index";

    private const string BakedKey = "TOP_baked";

    private const string PngMimeType = "image/png";

    private static readonly ConditionalWeakTable<GltfState, List<Image>> ParsedImages =
        new ConditionalWeakTable<GltfState, List<Image>>();

    public static void SetBaked(GltfState state, bool baked)
    {
        state.SetAdditionalData(BakedKey, baked);
    }

    public static IReadOnlyDictionary<Texture2D, Image>? TakeImages(GltfState state)
    {
        if (!ParsedImages.TryGetValue(state, out var images))
        {
            images = [];
        }

        ParsedImages.Remove(state);

        var textures = state.Images.Where(texture => texture != null).ToList();

        if (textures.Count != images.Count)
        {
            return null;
        }

        var sources = new System.Collections.Generic.Dictionary<Texture2D, Image>();

        for (var i = 0; i < textures.Count; i++)
        {
            if (textures[i].GetWidth() != images[i].GetWidth() || textures[i].GetHeight() != images[i].GetHeight())
            {
                return null;
            }

            sources[textures[i]] = images[i];
        }

        return sources;
    }

    public override Error _ParseImageData(GltfState state, byte[] imageData, string mimeType, Image retImage)
    {
        ParsedImages.GetOrCreateValue(state).Add(retImage);

        if (mimeType != PngMimeType)
        {
            Log.Warning($"{state.GetSceneName()}: a {mimeType} image gets no mipmaps");

            return Error.Ok;
        }

        var error = retImage.LoadPngFromBuffer(imageData);

        if (error != Error.Ok)
        {
            Log.Warning($"{state.GetSceneName()}: an image did not decode: {error}");

            return Error.Ok;
        }

        if (retImage.GenerateMipmaps() is var mipmapError and not Error.Ok)
        {
            Log.Warning($"{state.GetSceneName()}: an image has no mipmaps: {mipmapError}");
        }

        return Error.Ok;
    }

    public override Error _ImportPostParse(GltfState state)
    {
        var descriptions = MaterialDescriptions.Resolve(state);

        if (descriptions.Count == 0)
        {
            return Error.Ok;
        }

        var parsed = state.Materials;
        var replacements = new Array<Material>();
        var skinned = FindSkinnedMaterials(state, parsed);
        var baked = state.GetAdditionalData(BakedKey).AsBool();

        for (var i = 0; i < parsed.Count; i++)
        {
            var description = i < descriptions.Count ? descriptions[i] : new JObject();
            var skinning = !baked ? Skinning.None : skinned.Contains(i) ? Skinning.Skinned : Skinning.Rigid;
            var material = ModelShaderBuilder.CreateMaterial(
                RenderStateReader.Read(description),
                ReadBaseColorTexture(state, description),
                skinning);

            material.ResourceName = parsed[i].ResourceName;
            material.SetMeta(MaterialIndexMeta, i);
            replacements.Add(material);
        }

        ReplaceSurfaceMaterials(state, parsed, replacements);
        state.Materials = replacements;

        return Error.Ok;
    }

    public override Error _ImportPost(GltfState state, Node root)
    {
        TopImportMarker.Stamp(root);

        MaterialTracks.AddPlayers(root, state.Materials,
            ReadExtras(MaterialDescriptions.Resolve(state)),
            index => ResolveTexture(state, index));

        MoveAdditiveMeshesToEffects(root);

        return Error.Ok;
    }

    private static void MoveAdditiveMeshesToEffects(Node root)
    {
        foreach (var mesh in root.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>())
        {
            if (mesh.Mesh is { } shape && Enumerable.Range(0, shape.GetSurfaceCount()).Any(surface =>
                    shape.SurfaceGetMaterial(surface) is ShaderMaterial { Shader: { } shader }
                    && ModelShaderBuilder.IsAdditive(shader)))
            {
                mesh.Layers = RenderLayers.Effects;
            }
        }
    }

    private static IReadOnlyList<MaterialExtras?> ReadExtras(IReadOnlyList<JObject> descriptions)
    {
        var extras = new MaterialExtras?[descriptions.Count];

        for (var i = 0; i < extras.Length; i++)
        {
            extras[i] = RenderStateReader.TryReadExtras(descriptions[i], out var read) ? read : null;
        }

        return extras;
    }

    private static HashSet<int> FindSkinnedMaterials(GltfState state, Array<Material> parsed)
    {
        var skinned = new HashSet<int>();
        var meshes = state.Meshes;

        foreach (var node in state.Nodes)
        {
            if (node.Skin < 0 || node.Mesh < 0)
            {
                continue;
            }

            var surfaces = meshes[node.Mesh].Mesh;

            for (var surface = 0; surface < surfaces.GetSurfaceCount(); surface++)
            {
                skinned.Add(parsed.IndexOf(surfaces.GetSurfaceMaterial(surface)));
            }
        }

        return skinned;
    }

    private static void ReplaceSurfaceMaterials(GltfState state, Array<Material> parsed,
        Array<Material> replacements)
    {
        foreach (var mesh in state.Meshes)
        {
            var surfaces = mesh.Mesh;

            for (var surface = 0; surface < surfaces.GetSurfaceCount(); surface++)
            {
                var index = parsed.IndexOf(surfaces.GetSurfaceMaterial(surface));

                if (index >= 0)
                {
                    surfaces.SetSurfaceMaterial(surface, replacements[index]);
                }
            }
        }
    }

    private static Texture2D? ReadBaseColorTexture(GltfState state, JObject description)
    {
        if (description["pbrMetallicRoughness"] is not JObject pbr
            || pbr["baseColorTexture"] is not JObject described
            || described.Value<int?>("index") is not { } index)
        {
            return null;
        }

        return ResolveTexture(state, index);
    }

    private static Texture2D? ResolveTexture(GltfState state, int index)
    {
        var textures = state.Textures;

        if (index < 0 || index >= textures.Count)
        {
            return null;
        }

        var images = state.Images;
        var source = textures[index].SrcImage;

        return source >= 0 && source < images.Count ? images[source] : null;
    }
}
