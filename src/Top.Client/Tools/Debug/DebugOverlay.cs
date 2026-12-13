using System;
using System.Collections.Generic;
using Godot;
using Top.Client.Core;
using Top.Client.Messages;
using Top.Client.Tools.Debug.Audio;
using Top.Client.Tools.Debug.Crowd;
using Top.Client.Tools.Debug.Effects;
using Top.Client.Tools.Debug.Languages;
using Top.Client.Tools.Debug.MapOverlays;
using Top.Client.Tools.Debug.Mounts;
using Top.Client.Tools.Debug.Packets;
using Top.Client.Tools.Debug.Performance;
using Top.Client.Tools.Debug.ServerPaths;
using Top.Client.Tools.Debug.Themes;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;

namespace Top.Client.Tools.Debug;

public partial class DebugOverlay : CanvasLayer
{
    public static readonly StringName MenuAction = "debug_menu";

    private const int TopLayer = 128;

    private readonly DebugMenu _menu = new DebugMenu();

    private DebugFeature[] _features = [];

    private CrowdFeature _crowdFeature = null!;

    private IServerConnection _connection = null!;

    private ActiveTheme _activeTheme = null!;

    private Localizer _localizer = null!;

    private ClientSettings _settings = null!;

    public PacketLog PacketLog { get; } = new PacketLog();

    public void Setup(IServerConnection connection, ActiveTheme activeTheme, Localizer localizer,
        ClientSettings settings)
    {
        _connection = connection;
        _activeTheme = activeTheme;
        _localizer = localizer;
        _settings = settings;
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
            new MountsFeature(_settings),
            new EffectViewerFeature(this),
            new MapOverlayFeature("Cell grid", (grid, _) => new CellGridMeshBuilder(grid)),
            new MapOverlayFeature("Cell height color", (grid, _) => new CellHeightMeshBuilder(grid)),
            new MapOverlayFeature("Blocked cells", (grid, walkability) => new BlockedCellMeshBuilder(grid, walkability))
        ];

        var themePicker = new ThemePicker();

        themePicker.Setup(_activeTheme, _settings);

        var languagePicker = new LanguagePicker();

        languagePicker.Setup(_localizer, _settings);

        var volumePanel = new VolumePanel();

        volumePanel.Setup(_settings);

        _menu.Setup(_features, themePicker, languagePicker, volumePanel);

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
