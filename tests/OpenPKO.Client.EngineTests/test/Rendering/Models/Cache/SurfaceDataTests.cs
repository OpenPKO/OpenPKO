using System;
using System.IO;
using System.Linq;
using GdUnit4;
using Godot;
using Godot.Collections;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Cache;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Models.Cache;

[TestSuite]
[RequireGodotRuntime]
public class SurfaceDataTests
{
    private const uint NamedSkinBindsFlag = 16;

    private static readonly string[] Keys =
    [
        "format", "primitive", "vertex_data", "vertex_count", "attribute_data", "skin_data", "aabb", "uv_scale",
        "index_data", "index_count", "bone_aabbs"
    ];

    [TestCase("models/character/0000000000.glb")]
    [TestCase("models/item/00255170.glb")]
    [TestCase("models/scene/bl-bd001.glb")]
    [TestCase("models/scene/nml-bd083.glb")]
    [TestCase("models/character/0272.glb")]
    public void Surface_data_equals_the_surfaces_of_the_rendering_server(string contentPath)
    {
        ModelFactory.RegisterExtensions();

        var state = new GltfState();
        var path = Path.Combine(TestContent.ServerContent.ContentRoot.Folder, contentPath);

        AssertThat(new GltfDocument().AppendFromFile(path, state, NamedSkinBindsFlag)).IsEqual(Error.Ok);

        var meshes = state.GetMeshes().Select(mesh => mesh.Mesh).ToList();

        AssertThat(meshes).IsNotEmpty();

        foreach (var mesh in meshes)
        {
            var expected = mesh.GetMesh().Get("_surfaces").AsGodotArray();

            AssertThat(expected.Count).IsEqual(mesh.GetSurfaceCount());

            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                var actual = SurfaceData.CreateFromArrays(mesh.GetSurfacePrimitiveType(surface),
                    mesh.GetSurfaceArrays(surface), (Mesh.ArrayFormat)mesh.GetSurfaceFormat(surface));
                var known = expected[surface].AsGodotDictionary();

                AssertThat(actual).IsNotNull();

                foreach (var key in Keys)
                {
                    AssertThat(actual!.ContainsKey(key)).OverrideFailureMessage(
                        $"{contentPath} surface {surface}: {key} is {(known.ContainsKey(key) ? "missing" : "extra")}")
                        .IsEqual(known.ContainsKey(key));

                    if (known.ContainsKey(key))
                    {
                        AssertThat(IsSame(actual[key], known[key])).OverrideFailureMessage(
                            $"{contentPath} surface {surface}: {key} {Describe(actual[key], known[key])}").IsTrue();
                    }
                }
            }
        }
    }

    private static bool IsSame(Variant actual, Variant expected)
    {
        return actual.VariantType == Variant.Type.PackedByteArray
            ? actual.AsByteArray().SequenceEqual(expected.AsByteArray())
            : actual.VariantType == Variant.Type.Array
                ? actual.AsGodotArray().RecursiveEqual(expected.AsGodotArray())
                : Equals(actual.Obj, expected.Obj);
    }

    private static string Describe(Variant actual, Variant expected)
    {
        if (actual.VariantType != Variant.Type.PackedByteArray)
        {
            return $"is {actual}, the rendering server has {expected}";
        }

        var actualBytes = actual.AsByteArray();
        var expectedBytes = expected.AsByteArray();
        var differences = Enumerable.Range(0, Math.Min(actualBytes.Length, expectedBytes.Length))
            .Where(index => actualBytes[index] != expectedBytes[index])
            .ToList();

        return $"has {actualBytes.Length} bytes against {expectedBytes.Length}, {differences.Count} differ: "
               + string.Join(", ", differences.Take(8).Select(index =>
                   $"byte {index} is {actualBytes[index]} against {expectedBytes[index]}"));
    }
}
