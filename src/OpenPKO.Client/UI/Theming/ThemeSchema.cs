using System;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenPKO.Client.UI.Theming;

public static class ThemeSchema
{
    private const string ColorPattern =
        @"^\s*(#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})|\{[^}]+\}|(alpha|mix|lighten|darken)\s*\(.*\))\s*$";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        IndentSize = 2,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Generate(byte[] baseTheme)
    {
        var baseColors = JsonNode.Parse(baseTheme)?["colors"]?.AsObject() ?? new JsonObject();
        var schema = new JsonObject
        {
            ["$schema"] = "http://json-schema.org/draft-07/schema#",
            ["title"] = "Tales of Pirates theme",
            ["type"] = "object",
            ["required"] = new JsonArray("id"),
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject
            {
                ["$schema"] = new JsonObject { ["type"] = "string" },
                ["id"] = Text("Namespaced ID of the theme. Another theme names it in extends."),
                ["name"] = Text("Name of the theme in the theme list."),
                ["extends"] = Text("ID of the one theme that this theme takes each key that it does not give from."),
                ["abstract"] = new JsonObject
                {
                    ["type"] = "boolean",
                    ["description"] = "An abstract theme is only a base for other themes. A player cannot select it."
                },
                ["colors"] = Group(ThemeGroup.Colors, "Color of each part of the UI.", baseColors),
                ["fonts"] = Group(ThemeGroup.Fonts, "Font face of each kind of text.", baseColors),
                ["shapes"] = Group(ThemeGroup.Shapes, "Corner radius, border width and shadow geometry.", baseColors),
                ["cursors"] = Group(ThemeGroup.Cursors, "Cursor art of each cursor state.", baseColors)
            }
        };

        return schema.ToJsonString(Options) + "\n";
    }

    private static JsonObject Text(string description)
    {
        return new JsonObject { ["type"] = "string", ["description"] = description };
    }

    private static JsonObject Group(ThemeGroup group, string description, JsonObject baseColors)
    {
        var properties = new JsonObject();

        foreach (var key in ThemeRegistry.All.Where(key => key.Group == group))
        {
            properties[key.Name] = Describe(key, baseColors);
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["description"] = description,
            ["additionalProperties"] = false,
            ["properties"] = properties
        };
    }

    private static JsonObject Describe(ThemeKey key, JsonObject baseColors)
    {
        var entry = key switch
        {
            ColorKey => new JsonObject { ["type"] = "string", ["pattern"] = ColorPattern },
            FontKey => FontValue(),
            ShadowKey => ShadowValue(),
            ShapeKey => new JsonObject { ["type"] = "integer", ["minimum"] = 0 },
            CursorStateKey => CursorValue(),
            _ => throw new InvalidOperationException($"the key type {key.GetType().Name} has no schema")
        };

        entry["description"] = key switch
        {
            ColorKey when baseColors[key.Name] is { } value => $"{key.Description} Base value: {value}.",
            ColorKey => $"{key.Description} Role.",
            CursorStateKey { Fallback: { } fallback } => $"{key.Description} Without a value it takes {fallback.Name}, then normal.",
            CursorStateKey { Name: not "normal" } => $"{key.Description} Without a value it takes normal.",
            _ => key.Description
        };

        return entry;
    }

    private static JsonObject FontValue()
    {
        var weights = new JsonObject();

        foreach (var weight in Enum.GetValues<FontWeight>())
        {
            weights[weight.ToString().ToLowerInvariant()] = new JsonObject { ["type"] = "string" };
        }

        return new JsonObject
        {
            ["oneOf"] = new JsonArray(
                new JsonObject
                {
                    ["type"] = "object",
                    ["required"] = new JsonArray("file"),
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject { ["file"] = new JsonObject { ["type"] = "string" } }
                },
                new JsonObject
                {
                    ["type"] = "object",
                    ["required"] = new JsonArray("files"),
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject
                    {
                        ["files"] = new JsonObject
                        {
                            ["type"] = "object",
                            ["additionalProperties"] = false,
                            ["properties"] = weights
                        }
                    }
                })
        };
    }

    private static JsonObject ShadowValue()
    {
        return new JsonObject
        {
            ["type"] = "object",
            ["required"] = new JsonArray("offset", "size"),
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject
            {
                ["offset"] = Pair("number"),
                ["size"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0 }
            }
        };
    }

    private static JsonObject CursorValue()
    {
        return new JsonObject
        {
            ["type"] = "object",
            ["required"] = new JsonArray("image", "frame", "hotspot"),
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject
            {
                ["image"] = Text("PNG strip: the frames in one row, left to right, each unique frame once."),
                ["frame"] = Pair("integer"),
                ["hotspot"] = new JsonObject
                {
                    ["oneOf"] = new JsonArray(Pair("integer"),
                        new JsonObject { ["type"] = "array", ["items"] = Pair("integer") })
                },
                ["steps"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "integer" } },
                ["ms"] = new JsonObject
                {
                    ["oneOf"] = new JsonArray(
                        new JsonObject { ["type"] = "integer" },
                        new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "integer" } })
                }
            }
        };
    }

    private static JsonObject Pair(string type)
    {
        return new JsonObject
        {
            ["type"] = "array",
            ["items"] = new JsonObject { ["type"] = type },
            ["minItems"] = 2,
            ["maxItems"] = 2
        };
    }
}
