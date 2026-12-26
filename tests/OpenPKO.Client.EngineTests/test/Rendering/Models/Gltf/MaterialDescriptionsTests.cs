using GdUnit4;
using Godot;
using OpenPKO.Client.Rendering.Models.Gltf;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Models.Gltf;

[TestSuite]
[RequireGodotRuntime]
public class MaterialDescriptionsTests
{
    [TestCase]
    public void Vertical_tab_in_a_material_string_survives_the_parse()
    {
        var json = Json.ParseString("{\"materials\":[{\"name\":\"a\\u000bb\"}]}").AsGodotDictionary();

        AssertThat(MaterialDescriptions.Parse(json)[0].Value<string>("name")).IsEqual("a\vb");
    }
}
