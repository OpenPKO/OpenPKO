using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Content;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Maps.Views;

public class MapImageSource(IContentSource source) : IDisposable
{
    private readonly Dictionary<string, ImageTexture> _textures = [];

    private readonly HashSet<string> _loading = [];

    private readonly HashSet<string> _kept = [];

    private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

    public event Action? ImageLoaded;

    public Texture2D? Find(string path)
    {
        return _textures.GetValueOrDefault(path);
    }

    public void Keep(IEnumerable<MapImageArea> areas)
    {
        _kept.Clear();

        foreach (var area in areas)
        {
            _kept.Add(area.Path);

            if (!_textures.ContainsKey(area.Path) && _loading.Add(area.Path))
            {
                Load(area.Path);
            }
        }

        foreach (var path in _textures.Keys.Where(path => !_kept.Contains(path)).ToList())
        {
            _textures.Remove(path, out var texture);
            texture!.Dispose();
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();

        foreach (var texture in _textures.Values)
        {
            texture.Dispose();
        }

        _textures.Clear();
    }

    private async void Load(string path)
    {
        var cancellationToken = _cancellation.Token;

        try
        {
            var image = await Task.Run(async () => Decode(await source.Read(path)), cancellationToken);

            _loading.Remove(path);

            if (cancellationToken.IsCancellationRequested || !_kept.Contains(path))
            {
                return;
            }

            _textures[path] = ImageTexture.CreateFromImage(image);
            ImageLoaded?.Invoke();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _loading.Remove(path);

            Log.Warning($"map image {path} did not load: {exception.Message}");
        }
    }

    private static Image Decode(byte[] bytes)
    {
        var image = new Image();
        var error = image.LoadWebpFromBuffer(bytes);

        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"the WebP decode gave {error}");
        }

        image.GenerateMipmaps();

        return image;
    }
}
