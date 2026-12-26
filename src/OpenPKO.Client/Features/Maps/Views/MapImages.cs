using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Godot;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Maps.Views;

public class MapImages(string folder, IReadOnlySet<Vector2I> parts, bool hasOverview)
{
    public const int PartMeters = 256;

    public const int OverviewMetersPerPixel = 4;

    private const string HashFile = "map.sha256";

    private const string OverviewFile = "overview.webp";

    public IReadOnlySet<Vector2I> Parts => parts;

    public bool HasOverview => hasOverview;

    public string OverviewPath => $"{folder}/{OverviewFile}";

    public string PathOf(Vector2I part)
    {
        return ToPartPath(folder, part);
    }

    public static MapImages Open(IContentSource source, MapEntry map, Vector2I mapSize)
    {
        var folder = Path.ChangeExtension(map.MapPath, null);
        var found = Enumerable.Range(0, CountParts(mapSize.Y))
            .SelectMany(partY => Enumerable.Range(0, CountParts(mapSize.X)).Select(partX => new Vector2I(partX, partY)))
            .Where(part => source.Exists(ToPartPath(folder, part)))
            .ToHashSet();

        if (found.Count == 0)
        {
            Log.Warning($"map {map.Name} has no images in {folder}, the map views show water");
        }
        else if (!IsBakedFrom(source, map, $"{folder}/{HashFile}"))
        {
            Log.Warning($"the images of map {map.Name} do not match its map file");
        }

        return new MapImages(folder, found, source.Exists($"{folder}/{OverviewFile}"));
    }

    private static bool IsBakedFrom(IContentSource source, MapEntry map, string hashPath)
    {
        if (!source.Exists(hashPath))
        {
            return false;
        }

        using var hashStream = source.Open(hashPath);
        using var reader = new StreamReader(hashStream, Encoding.UTF8);
        using var mapStream = source.Open(map.MapPath);

        return reader.ReadToEnd().Trim() == Convert.ToHexStringLower(SHA256.HashData(mapStream));
    }

    private static string ToPartPath(string folder, Vector2I part)
    {
        return $"{folder}/detail_{part.X}_{part.Y}.webp";
    }

    private static int CountParts(int tiles)
    {
        return (tiles + PartMeters - 1) / PartMeters;
    }
}
