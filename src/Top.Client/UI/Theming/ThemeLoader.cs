using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Top.Content;
using Top.Logging;

namespace Top.Client.UI.Theming;

public static partial class ThemeLoader
{
    private const string FileName = "theme.json";

    private static readonly Dictionary<string, ThemeGroup> Groups =
        Enum.GetValues<ThemeGroup>().ToDictionary(ToGroupName);

    private static readonly HashSet<string> HeaderNames = ["$schema", "id", "name", "extends", "abstract", "palette"];

    public static async Task<IReadOnlyList<ResolvedTheme>> Load(IContentSource source)
    {
        var files = new Dictionary<string, ThemeFile>();

        foreach (var path in source.List("")
                     .Where(path => path.EndsWith("/" + FileName, StringComparison.Ordinal))
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            var folder = path[..^(FileName.Length + 1)];

            if (Parse(folder, await source.Read(path)) is not { } file)
            {
                continue;
            }

            if (!files.TryAdd(file.Id, file))
            {
                Log.Error($"theme {file.Id}: the theme in {folder}/ has the same id as the theme in " +
                    $"{files[file.Id].Folder}/, which is used");
            }
        }

        var themes = new List<ResolvedTheme>();

        foreach (var file in files.Values.Where(file => !file.IsAbstract))
        {
            if (Resolve(file, files, source) is { } theme)
            {
                themes.Add(theme);
            }
        }

        return themes;
    }

    private static ThemeFile? Parse(string folder, byte[] content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);

            return Parse(folder, document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            Log.Error($"theme {folder}: the theme file is not valid: {exception.Message}");

            return null;
        }
    }

    private static ThemeFile? Parse(string folder, JsonElement root)
    {
        if (!root.TryGetProperty("id", out var idElement) || idElement.GetString() is not { Length: > 0 } id)
        {
            Log.Error($"theme {folder}: the theme has no id");

            return null;
        }

        var file = new ThemeFile(
            id,
            root.TryGetProperty("name", out var name) ? name.GetString() ?? id : id,
            root.TryGetProperty("extends", out var extends) ? extends.GetString() : null,
            root.TryGetProperty("abstract", out var isAbstract) && isAbstract.GetBoolean(),
            folder);

        foreach (var property in root.EnumerateObject())
        {
            if (property.Name == "palette")
            {
                ParsePalette(file, property.Value);
            }
            else if (Groups.TryGetValue(property.Name, out var group))
            {
                ParseGroup(file, group, property.Name, property.Value);
            }
            else if (!HeaderNames.Contains(property.Name))
            {
                Log.Warning($"theme {id}: the group {property.Name} is not known and is ignored");
            }
        }

        return file;
    }

    private static void ParsePalette(ThemeFile file, JsonElement palette)
    {
        foreach (var entry in palette.EnumerateObject())
        {
            if (entry.Value.ValueKind == JsonValueKind.String && ParseHex(entry.Value.GetString()!) is { } color)
            {
                file.Palette[entry.Name] = color;
            }
            else
            {
                Log.Error($"theme {file.Id}: the palette entry {entry.Name} is not a hex colour");
            }
        }
    }

    private static void ParseGroup(
        ThemeFile file,
        ThemeGroup group,
        string groupName,
        JsonElement values)
    {
        foreach (var entry in values.EnumerateObject())
        {
            if (!ThemeRegistry.ByName.TryGetValue(entry.Name, out var key))
            {
                Log.Warning($"theme {file.Id}, key {entry.Name}: the key is not known and is ignored");
            }
            else if (key.Group != group)
            {
                Log.Warning(
                    $"theme {file.Id}, key {entry.Name}: the key is not in the group {groupName} and is ignored");
            }
            else
            {
                file.Values[key] = entry.Value.Clone();
            }
        }
    }

    private static ResolvedTheme? Resolve(
        ThemeFile file,
        IReadOnlyDictionary<string, ThemeFile> files,
        IContentSource source)
    {
        if (ResolveInheritanceChain(file, files) is not { } chain)
        {
            return null;
        }

        var values = new Dictionary<ThemeKey, object>();
        var missing = new List<ThemeKey>();
        var isValid = true;

        foreach (var key in ThemeRegistry.All)
        {
            if (FindDeclaration(key, chain) is not { } declaration)
            {
                if (key is not CursorStateKey || key == ThemeRegistry.CursorNormal)
                {
                    missing.Add(key);
                }

                continue;
            }

            try
            {
                values[key] = ParseValue(declaration.Key, declaration.File.Values[declaration.Key], declaration.File, source);
            }
            catch (Exception exception) when (exception is FormatException or InvalidOperationException
                                                  or KeyNotFoundException or IndexOutOfRangeException
                                                  or ArgumentException)
            {
                Log.Error(
                    $"theme {file.Id}, key {key.Name}: the value from {declaration.File.Id} is not valid: {exception.Message}");

                isValid = false;
            }
        }

        if (missing.Count > 0)
        {
            var groups = missing
                .GroupBy(key => key.Group)
                .Select(group => $"{ToGroupName(group.Key)} [{string.Join(", ", group.Select(key => key.Name))}]");

            Log.Error($"theme {file.Id}: the theme is not complete, it has no value for " + string.Join("; ", groups));

            return null;
        }

        return isValid ? new ResolvedTheme(file.Id, file.Name, values) : null;
    }

    private static Declaration? FindDeclaration(ThemeKey key, List<ThemeFile> chain)
    {
        for (var current = key; current != null; current = GetFallback(current))
        {
            if (chain.FirstOrDefault(theme => theme.Values.ContainsKey(current)) is { } file)
            {
                return new Declaration(current, file);
            }
        }

        return key is CursorStateKey && key != ThemeRegistry.CursorNormal
            ? FindDeclaration(ThemeRegistry.CursorNormal, chain)
            : null;
    }

    private static ThemeKey? GetFallback(ThemeKey key)
    {
        return key switch
        {
            ColorKey color => color.Fallback,
            CursorStateKey cursor => cursor.Fallback,
            _ => null
        };
    }

    private static List<ThemeFile>? ResolveInheritanceChain(
        ThemeFile file,
        IReadOnlyDictionary<string, ThemeFile> files)
    {
        var chain = new List<ThemeFile> { file };

        for (var current = file; current.Extends != null;)
        {
            if (!files.TryGetValue(current.Extends, out var parent))
            {
                Log.Error($"theme {file.Id}: {current.Id} extends {current.Extends}, which is not available");

                return null;
            }

            if (chain.Contains(parent))
            {
                Log.Error($"theme {file.Id}: the themes extend each other: " +
                    string.Join(" -> ", chain.Select(theme => theme.Id).Append(parent.Id)));

                return null;
            }

            chain.Add(parent);
            current = parent;
        }

        return chain;
    }

    private static object ParseValue(ThemeKey key, JsonElement element, ThemeFile declaring, IContentSource source)
    {
        return key switch
        {
            ColorKey => ParseColor(element.GetString() ?? "", declaring),
            FontKey fontKey => ParseFont(fontKey, element, declaring, source),
            ShapeKey => element.GetInt32(),
            ShadowKey => new ThemeShadow(ParseVector(element.GetProperty("offset")),
                element.GetProperty("size").GetInt32()),
            CursorStateKey => ParseCursor(element, declaring, source),
            _ => throw new InvalidOperationException($"the key type {key.GetType().Name} has no parser")
        };
    }

    private static Color ParseColor(string text, ThemeFile declaring)
    {
        if (PaletteReference().Match(text.Trim()) is not { Success: true } match)
        {
            return ParseHex(text) ??
                   throw new FormatException($"\"{text}\" is not a hex colour or a palette reference");
        }

        var name = match.Groups["name"].Value;

        if (!declaring.Palette.TryGetValue(name, out var color))
        {
            throw new FormatException($"the palette of {declaring.Id} has no entry {name}");
        }

        if (!match.Groups["alpha"].Success)
        {
            return color;
        }

        var alpha = float.Parse(match.Groups["alpha"].Value, CultureInfo.InvariantCulture);

        return alpha <= 1 ? color with { A = alpha } : throw new FormatException($"the alpha {alpha} is more than 1");
    }

    private static Color? ParseHex(string text)
    {
        return HexColor().IsMatch(text) ? Color.FromHtml(text) : null;
    }

    private static ThemeFontSource ParseFont(FontKey key, JsonElement element, ThemeFile declaring,
        IContentSource source)
    {
        if (element.TryGetProperty("file", out var file))
        {
            return new ThemeFontSource(ResolvePath(file.GetString(), declaring, source),
                new Dictionary<FontWeight, string>());
        }

        var files = new Dictionary<FontWeight, string>();

        foreach (var entry in element.GetProperty("files").EnumerateObject())
        {
            if (!Enum.TryParse<FontWeight>(entry.Name, true, out var weight) || !Enum.IsDefined(weight))
            {
                throw new FormatException($"{entry.Name} is not a font weight");
            }

            files[weight] = ResolvePath(entry.Value.GetString(), declaring, source);
        }

        if (key.Weights.Where(weight => !files.ContainsKey(weight)).ToList() is { Count: > 0 } absent)
        {
            throw new FormatException("there is no file for the weight " +
                                      string.Join(", ", absent).ToLowerInvariant());
        }

        return new ThemeFontSource(null, files);
    }

    private static ThemeCursor ParseCursor(JsonElement element, ThemeFile declaring, IContentSource source)
    {
        var hotspot = element.GetProperty("hotspot");
        var steps = element.TryGetProperty("steps", out var stepsElement) ? ParseIntegers(stepsElement) : null;
        var durations = element.TryGetProperty("ms", out var durationElement)
            ? durationElement.ValueKind == JsonValueKind.Array ? ParseIntegers(durationElement) : [durationElement.GetInt32()]
            : null;

        if (steps != null && durations is { Count: > 1 } && durations.Count != steps.Count)
        {
            throw new FormatException("a cursor with a duration for each step has the same number of steps");
        }

        var hotspots = hotspot[0].ValueKind == JsonValueKind.Array
            ? hotspot.EnumerateArray().Select(ParseVector2I).ToList()
            : [ParseVector2I(hotspot)];

        if (steps != null && hotspots.Count > 1 && steps.Any(step => step < 0 || step >= hotspots.Count))
        {
            throw new FormatException("a cursor with a hotspot for each frame has a step for each of those frames");
        }

        return new ThemeCursor(
            ResolvePath(element.GetProperty("image").GetString(), declaring, source),
            ParseVector2I(element.GetProperty("frame")),
            hotspots,
            steps,
            durations);
    }

    private static List<int> ParseIntegers(JsonElement element)
    {
        return element.EnumerateArray().Select(value => value.GetInt32()).ToList();
    }

    private static Vector2I ParseVector2I(JsonElement element)
    {
        return element.GetArrayLength() == 2
            ? new Vector2I(element[0].GetInt32(), element[1].GetInt32())
            : throw new FormatException("a frame size or a hotspot has two numbers: x and y");
    }

    private static string ResolvePath(string? relative, ThemeFile declaring, IContentSource source)
    {
        if (string.IsNullOrEmpty(relative))
        {
            throw new FormatException($"\"{relative}\" is not a path in the folder of {declaring.Id}");
        }

        var path = $"{declaring.Folder}/{relative}";

        return source.Exists(path)
            ? path
            : throw new FormatException($"there is no file {relative} in the folder of {declaring.Id}");
    }

    private static string ToGroupName(ThemeGroup group)
    {
        return group.ToString().ToLowerInvariant();
    }

    private static Vector2 ParseVector(JsonElement element)
    {
        return element.GetArrayLength() == 2
            ? new Vector2(element[0].GetSingle(), element[1].GetSingle())
            : throw new FormatException("an offset has two numbers: x and y");
    }

    [GeneratedRegex(@"^\{(?<name>[^}]+)\}(\s*/\s*(?<alpha>[0-9]*\.?[0-9]+))?$")]
    private static partial Regex PaletteReference();

    [GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex HexColor();

    private record Declaration(ThemeKey Key, ThemeFile File);

    private record ThemeFile(string Id, string Name, string? Extends, bool IsAbstract, string Folder)
    {
        public Dictionary<string, Color> Palette { get; } = new();

        public Dictionary<ThemeKey, JsonElement> Values { get; } = new();
    }
}
