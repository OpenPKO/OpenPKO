using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Tools.Debug.Crowd;
using OpenPKO.Client.Tools.Debug.Effects;
using OpenPKO.Client.Tools.Debug.MapOverlays;
using OpenPKO.Client.Tools.Debug.Packets;
using OpenPKO.Client.Tools.Debug.Performance;
using OpenPKO.Client.Tools.Debug.ServerPaths;

namespace OpenPKO.Client.Tools.Debug;

public partial class DebugOverlay : CanvasLayer
{
    public static readonly StringName MenuAction = "debug_menu";

    private const int TopLayer = 128;

    private readonly DebugMenu _menu = new DebugMenu();

    private DebugFeature[] _features = [];

    private CrowdFeature _crowdFeature = null!;

    private IServerConnection _connection = null!;

    public PacketLog PacketLog { get; } = new PacketLog();

    public void Setup(IServerConnection connection)
    {
        _connection = connection;
    }

    public override void _Ready()
    {
        Name = nameof(DebugOverlay);
        Layer = TopLayer;
        ProcessMode = ProcessModeEnum.Always;

        var serverPathRecorder = new ServerPathRecorder(_connection, TimeProvider.System);

        _crowdFeature = new CrowdFeature(this);

        _features =
        [
            new FpsLabelFeature(this),
            new PerformancePanelFeature(this),
            new PacketLogFeature(this, PacketLog),
            new ServerPathFeature(this, serverPathRecorder, ServerPathScope.Player),
            new ServerPathFeature(this, serverPathRecorder, ServerPathScope.OtherCharacters),
            _crowdFeature,
            new EffectViewerFeature(this),
            new MapOverlayFeature("Cell grid", (grid, _) => new CellGridMeshBuilder(grid)),
            new MapOverlayFeature("Cell height color", (grid, _) => new CellHeightMeshBuilder(grid)),
            new MapOverlayFeature("Blocked cells", (grid, walkability) => new BlockedCellMeshBuilder(grid, walkability))
        ];

        _menu.Setup(_features);

        AddWindow(_menu);
    }

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed(MenuAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        ToggleMenu();
    }

    public override void _Process(double delta)
    {
        var scene = GetTree().CurrentScene;

        foreach (var feature in _features)
        {
            feature.Apply(scene);
        }

        if (_menu.Visible)
        {
            _menu.Refresh(scene);
        }
    }

    public void RunCrowdBenchmarkOnWorldEntry(IReadOnlyList<CrowdSettings> scenes)
    {
        _crowdFeature.RunBenchmarkOnWorldEntry(scenes);
    }

    public void AddWindow(DebugWindow window)
    {
        window.MenuKeyPressed += ToggleMenu;

        AddChild(window);
    }

    private void ToggleMenu()
    {
        _menu.Visible = !_menu.Visible;
    }
}
