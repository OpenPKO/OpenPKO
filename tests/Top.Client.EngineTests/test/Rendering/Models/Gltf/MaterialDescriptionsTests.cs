using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GdUnit4;
using Godot;
using Newtonsoft.Json.Linq;
using Top.Client.Rendering.Models.Gltf;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Rendering.Models.Gltf;

[TestSuite]
[RequireGodotRuntime]
public class MaterialDescriptionsTests
{
    private const int GlbHeaderBytes = 12;

    private const string ModelFolder = "models";

    [TestCase]
    public void Vertical_tab_in_a_material_string_survives_the_parse()
    {
        var json = Json.ParseString("{\"materials\":[{\"name\":\"a\\u000bb\"}]}").AsGodotDictionary();

        AssertThat(MaterialDescriptions.Parse(json)[0].Value<string>("name")).IsEqual("a\vb");
    }

    [TestCase]
    public void Descriptions_equal_the_variant_walk_for_every_model_file()
    {
        var folder = Path.Combine(TestContent.ServerContent.ContentRoot.Folder, ModelFolder);
        var files = Directory.GetFiles(folder, "*.glb", SearchOption.AllDirectories);
        var differences = new List<string>();

        foreach (var file in files)
        {
            using var json = Json.ParseString(ReadJsonChunk(file)).AsGodotDictionary();
            var expected = json.TryGetValue("materials", out var described) ? ToJson(described) : new JArray();

            differences.AddRange(FindDifferences(expected, new JArray(MaterialDescriptions.Parse(json)), file));
        }

        AssertThat(files).IsNotEmpty();
        AssertThat(differences).IsEmpty();
    }

    private static IEnumerable<string> FindDifferences(JToken expected, JToken actual, string path)
    {
        switch (expected)
        {
            case JObject members when actual is JObject:
                var names = members.Properties().Select(property => property.Name).ToList();

                if (!names.Order().SequenceEqual(((JObject)actual).Properties().Select(property => property.Name).Order()))
                {
                    return [$"{path}: members differ"];
                }

                return names.SelectMany(name => FindDifferences(members[name]!, actual[name]!, $"{path}.{name}"));
            case JArray items when actual is JArray:
                return items.Count != actual.Count()
                    ? [$"{path}: length differs"]
                    : items.SelectMany((item, i) => FindDifferences(item, actual[i]!, $"{path}[{i}]"));
            case JValue { Type: JTokenType.Float or JTokenType.Integer } number:
                return actual is JValue { Type: JTokenType.Float or JTokenType.Integer } && actual.Value<double>() == number.Value<double>()
                    ? []
                    : [$"{path}: {expected} is not {actual}"];
            default:
                return JToken.DeepEquals(expected, actual) ? [] : [$"{path}: {expected} is not {actual}"];
        }
    }

    private static string ReadJsonChunk(string file)
    {
        using var reader = new BinaryReader(File.OpenRead(file));

        reader.ReadBytes(GlbHeaderBytes);

        var length = reader.ReadInt32();

        reader.ReadInt32();

        return Encoding.UTF8.GetString(reader.ReadBytes(length));
    }

    private static JToken ToJson(Variant value)
    {
        switch (value.VariantType)
        {
            case Variant.Type.Dictionary:
                using (var members = value.AsGodotDictionary())
                {
                    var described = new JObject();

                    foreach (var member in members)
                    {
                        described[member.Key.AsString()] = ToJson(member.Value);
                    }

                    return described;
                }
            case Variant.Type.Array:
                using (var items = value.AsGodotArray())
                {
                    return new JArray(items.Select(ToJson));
                }
            case Variant.Type.Bool:
                return new JValue(value.AsBool());
            case Variant.Type.Int:
                return new JValue(value.AsInt64());
            case Variant.Type.Float:
                return new JValue(value.AsDouble());
            case Variant.Type.String or Variant.Type.StringName:
                return new JValue(value.AsString());
            default:
                return JValue.CreateNull();
        }
    }
}
