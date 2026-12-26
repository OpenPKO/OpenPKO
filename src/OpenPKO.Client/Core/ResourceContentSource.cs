using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Content;
using FileAccess = Godot.FileAccess;

namespace OpenPKO.Client.Core;

public class ResourceContentSource(string root) : IContentSource
{
    public Task<byte[]> Read(string path)
    {
        var file = Resolve(path);

        if (FileAccess.FileExists(file))
        {
            return Task.FromResult(FileAccess.GetFileAsBytes(file));
        }

        return IsImportedFont(file)
            ? Task.FromResult(ResourceLoader.Load<FontFile>(file).Data)
            : Task.FromException<byte[]>(new FileNotFoundException($"No content at {path}", path));
    }

    public Stream Open(string path)
    {
        var file = FileAccess.Open(Resolve(path), FileAccess.ModeFlags.Read)
                   ?? throw new FileNotFoundException($"No content at {path}", path);

        return new FileAccessStream(file);
    }

    public bool Exists(string path)
    {
        var file = Resolve(path);

        return FileAccess.FileExists(file) || IsImportedFont(file);
    }

    public IEnumerable<string> List(string prefix)
    {
        var folder = prefix.TrimEnd('/');

        return ListFiles(folder.Length == 0 ? root : Resolve(folder))
            .Select(file => file[(root.Length + 1)..])
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private string Resolve(string path)
    {
        return $"{root}/{path}";
    }

    // An export keeps an imported font only as its FontFile resource, which holds the font file bytes.
    private static bool IsImportedFont(string file)
    {
        return ResourceLoader.Exists(file, nameof(FontFile));
    }

    private static IEnumerable<string> ListFiles(string folder)
    {
        return DirAccess.GetFilesAt(folder)
            .Select(file => $"{folder}/{file}")
            .Concat(DirAccess.GetDirectoriesAt(folder).SelectMany(child => ListFiles($"{folder}/{child}")));
    }
}
