using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Godot;
using Newtonsoft.Json.Linq;

namespace OpenPKO.Client.Rendering.Models.Gltf;

public static class MaterialDescriptions
{
    private const string MaterialsKey = "materials";

    private static readonly ConditionalWeakTable<GltfState, IReadOnlyList<JObject>> Resolved =
        new ConditionalWeakTable<GltfState, IReadOnlyList<JObject>>();

    // Godot writes U+000B as \v, which is not a JSON escape. The regex replaces \v only when an odd number of
    // backslashes come before the v.
    private static readonly Regex VerticalTab = new Regex(@"(?<!\\)((?:\\\\)*)\\v", RegexOptions.Compiled);

    public static IReadOnlyList<JObject> Resolve(GltfState state)
    {
        return Resolved.GetValue(state, known => Parse(known.Json));
    }

    public static void Release(GltfState state)
    {
        Resolved.Remove(state);
    }

    public static IReadOnlyList<JObject> Parse(Godot.Collections.Dictionary json)
    {
        if (!json.TryGetValue(MaterialsKey, out var described))
        {
            return [];
        }

        using (described)
        {
            var text = VerticalTab.Replace(Json.Stringify(described, fullPrecision: true), "$1\\u000b");

            return JArray.Parse(text).Select(material => material as JObject ?? new JObject()).ToList();
        }
    }
}
