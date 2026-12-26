using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Logging;

namespace OpenPKO.Client.Tools;

public partial class MapViewer : Node3D
{
    private const float EyeHeight = 24f;

    private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

    private ServerContent _content = null!;

    [Export] public int MapId { get; set; } = 1;

    [Export] public FlyCamera Camera { get; set; } = null!;

    [Export] public Map Map { get; set; } = null!;

    public void Setup(ServerContent content)
    {
        _content = content;
    }

    public override void _Ready()
    {
        var effects = new EffectRenderer();

        effects.Setup(_content.TextureCache, _content.ModelFactory, _content.EffectLibrary, _content.TableReader);
        AddChild(effects);

        Map.Setup(_content, effects);

        EnterMap();
    }

    public override void _Process(double delta)
    {
        if (Camera != null)
        {
            Map.SetStreamingCenter(Camera.GlobalPosition);
        }
    }

    public override void _ExitTree()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
    }

    private async void EnterMap()
    {
        try
        {
            await LoadMap(_cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Log.Error($"map {MapId} broke while loading", exception);
        }
    }

    private async Task LoadMap(CancellationToken cancellationToken)
    {
        await Map.Load(lookup => lookup.FindById(MapId), cancellationToken: cancellationToken);

        PointCamera();

        Log.Info($"streaming {Map.Entry.DisplayName} ({Map.Entry.MapPath}) from {_content.ContentRoot}");
    }

    private void PointCamera()
    {
        if (Camera == null)
        {
            return;
        }

        var start = Map.Entry.StartPosition;
        var ground = Mathf.Max(Map.Grid.HeightAt(start.X, start.Y), 0f);
        var eye = MapSpace.ToWorld(start.X, start.Y, ground + EyeHeight);

        Camera.PointAt(eye, MapSpace.ToWorld(start.X + 20f, start.Y + 20f, ground));
    }
}
