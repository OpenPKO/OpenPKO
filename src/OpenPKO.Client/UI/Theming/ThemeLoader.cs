using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Content;
using OpenPKO.Logging;

namespace OpenPKO.Client.UI.Theming;

public static class ThemeLoader
{
    private const string BaseId = "top:base";

    private const string FileName = "theme.json";

    private static readonly Dictionary<string, ThemeGroup> Groups =
        Enum.GetValues<ThemeGroup>().ToDictionary(ToGroupName);

    private static readonly HashSet<string> HeaderNames = ["$schema", "id", "name", "extends", "abstract"];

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
                Log.Error($"theme {id}: the palette group is not supported, give each color as a hex value");

                return null;
            }

            if (Groups.TryGetValue(property.Name, out var group))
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

        if (chain.All(theme => theme.Id != BaseId))
        {
            Log.Error($"theme {file.Id}: the theme does not extend {BaseId} and is not selectable");

            return null;
        }

        var declarations = new Dictionary<ThemeKey, Declaration>();
        var missing = new List<ThemeKey>();

        foreach (var key in ThemeRegistry.All)
        {
            if (FindDeclaration(key, chain) is { } declaration)
            {
                declarations[key] = declaration;
            }
            else if (key is not CursorStateKey || key == ThemeRegistry.CursorNormal)
            {
                missing.Add(key);
            }
        }

        var colors = new ColorResolver(file, declarations);
        var values = new Dictionary<ThemeKey, object>();
        var isValid = true;

        foreach (var (key, declaration) in declarations)
        {
            try
            {
                values[key] = key is ColorKey colorKey
                    ? colors.Get(colorKey)
                    : ParseValue(declaration.Key, declaration.File.Values[declaration.Key], declaration.File, source);
            }
            catch (ReportedException)
            {
                isValid = false;
            }
            catch (Exception exception) when (IsValueError(exception))
            {
                LogValueError(file, key, declaration, exception);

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

    private static bool IsValueError(Exception exception)
    {
        return exception is FormatException or InvalidOperationException or KeyNotFoundException
            or IndexOutOfRangeException or ArgumentException;
    }

    private static void LogValueError(ThemeFile theme, ThemeKey key, Declaration declaration, Exception exception)
    {
        Log.Error(
            $"theme {theme.Id}, key {key.Name}: the value from {declaration.File.Id} is not valid: {exception.Message}");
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
        return (key as CursorStateKey)?.Fallback;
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
            FontKey fontKey => ParseFont(fontKey, element, declaring, source),
            ShapeKey => element.GetInt32(),
            ShadowKey => new ThemeShadow(ParseVector(element.GetProperty("offset")),
                element.GetProperty("size").GetInt32()),
            CursorStateKey => ParseCursor(element, declaring, source),
            _ => throw new InvalidOperationException($"the key type {key.GetType().Name} has no parser")
        };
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

    private record Declaration(ThemeKey Key, ThemeFile File);

    private class ReportedException : Exception;

    private class ColorResolver(ThemeFile theme, IReadOnlyDictionary<ThemeKey, Declaration> declarations)
    {
        private readonly Dictionary<ColorKey, Color?> _resolved = new();

        private readonly List<ColorKey> _resolving = [];

        public Color Get(ColorKey key)
        {
            if (_resolved.TryGetValue(key, out var known))
            {
                return known ?? throw new ReportedException();
            }

            if (_resolving.IndexOf(key) is var start and >= 0)
            {
                var cycle = _resolving[start..];

                Log.Error($"theme {theme.Id}: the color keys reference each other: " +
                    string.Join(" -> ", cycle.Append(key).Select(member => member.Name)));

                cycle.ForEach(member => _resolved[member] = null);

                throw new ReportedException();
            }

            if (!declarations.TryGetValue(key, out var declaration))
            {
                throw new ReportedException();
            }

            _resolving.Add(key);

            try
            {
                var color = Evaluate(key, declaration);

                _resolved[key] = color;

                return color;
            }
            catch (ReportedException)
            {
                _resolved[key] = null;

                throw;
            }
            catch (Exception exception) when (IsValueError(exception))
            {
                LogValueError(theme, key, declaration, exception);

                _resolved[key] = null;

                throw new ReportedException();
            }
            finally
            {
                _resolving.Remove(key);
            }
        }

        private Color Evaluate(ColorKey key, Declaration declaration)
        {
            return ColorExpression.Evaluate(
                declaration.File.Values[key].GetString() ?? "",
                name => ResolveReference(key, name));
        }

        private Color ResolveReference(ColorKey key, string name)
        {
            return ThemeRegistry.ByName.GetValueOrDefault(name) switch
            {
                ColorKey target when IsData(key) && !IsData(target) =>
                    throw new FormatException($"a data. key references only data. keys, and {name} is not one"),
                ColorKey target => Get(target),
                not null => throw new FormatException($"{name} is not a color key"),
                null => throw new FormatException($"{name} is not a color key")
            };
        }

        private static bool IsData(ColorKey key)
        {
            return key.Name.StartsWith("data.", StringComparison.Ordinal);
        }
    }

    private record ThemeFile(string Id, string Name, string? Extends, bool IsAbstract, string Folder)
    {
        public Dictionary<ThemeKey, JsonElement> Values { get; } = new();
    }
}
