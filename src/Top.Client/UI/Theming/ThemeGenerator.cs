using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Top.Client.UI.Theming;

public static partial class ThemeGenerator
{
    private const string ProbePath = "user://theme_generator_probe.tres";

    public static bool IsCurrent(Theme theme, string path)
    {
        AssignId(theme, "", [ProbePath, path], []);
        Save(theme, ProbePath);

        return FileAccess.FileExists(path) && ToComparableText(FileAccess.GetFileAsString(path)) == ToComparableText(FileAccess.GetFileAsString(ProbePath));
    }

    public static bool Write(Theme theme, string path)
    {
        if (IsCurrent(theme, path))
        {
            return false;
        }

        DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
        Save(theme, path);

        return true;
    }

    public static bool WriteText(string text, string path)
    {
        if (FileAccess.FileExists(path) && FileAccess.GetFileAsString(path).ReplaceLineEndings("\n") == text)
        {
            return false;
        }

        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write)
                         ?? throw new System.IO.IOException($"the file {path} did not open ({FileAccess.GetOpenError()})");

        file.StoreString(text);

        return true;
    }

    private static string ToComparableText(string text)
    {
        return Uid().Replace(text[(text.IndexOf('\n') + 1)..], "");
    }

    private static void Save(Theme theme, string path)
    {
        var error = ResourceSaver.Save(theme, path);

        if (error != Error.Ok)
        {
            throw new System.IO.IOException($"the theme did not save to {path} ({error})");
        }
    }

    private static void AssignId(Resource resource, string id, string[] targets, HashSet<Resource> named)
    {
        if (!named.Add(resource))
        {
            return;
        }

        if (id.Length > 0 && resource.ResourcePath is { Length: > 0 } path && !path.Contains("::"))
        {
            foreach (var target in targets)
            {
                resource.SetIdForPath(target, ToIdentifier(path.TrimPrefix("res://")));
            }

            return;
        }

        if (id.Length > 0 && string.IsNullOrEmpty(resource.ResourceSceneUniqueId))
        {
            resource.ResourceSceneUniqueId = ToIdentifier(id);
        }

        foreach (var property in resource.GetPropertyList())
        {
            if (((PropertyUsageFlags)property["usage"].AsInt64() & PropertyUsageFlags.Storage) == 0)
            {
                continue;
            }

            var name = property["name"].AsString();
            var child = id.Length == 0 ? name : $"{id}_{name}";

            switch (resource.Get(name).Obj)
            {
                case Resource nested:
                    AssignId(nested, child, targets, named);
                    break;
                case Godot.Collections.Array array:
                    foreach (var (item, index) in array.Select((item, index) => (item, index)))
                    {
                        if (item.Obj is Resource element)
                        {
                            AssignId(element, $"{child}_{index}", targets, named);
                        }
                    }

                    break;
            }
        }
    }

    private static string ToIdentifier(string text)
    {
        return NotIdentifier().Replace(text, "_");
    }

    [GeneratedRegex("[^A-Za-z0-9_]")]
    private static partial Regex NotIdentifier();

    [GeneratedRegex(" uid=\"uid://[^\"]*\"")]
    private static partial Regex Uid();
}
