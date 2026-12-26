using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Views;

public partial class MapWindow : WindowFrame
{
    private const float LargestScale = 4f;

    private const float OpenScale = 1.5f;

    private const float DetailScale = 0.5f;

    private const float DragDistance = 4f;

    private const float SpawnAreaFill = 0.18f;

    private const float SpawnAreaBorderWidth = 1.5f;

    private const float FaintSpawnAreaFill = 0.07f;

    private const float FaintSpawnAreaBorder = 0.55f;

    private const float FaintSpawnAreaBorderWidth = 1f;

    private const int TipLevelSeparation = 16;

    private const string MonsterLevelKey = "map.monster-level";

    private static readonly Vector2 TipOffset = new Vector2(16f, 12f);

    private static readonly Vector2 TipInset = new Vector2(8f, 8f);

    private static readonly StringName FontColorName = "font_color";

    private static readonly Vector2 SmallestMapControlSize = new Vector2(480f, 320f);

    private IReadOnlyList<MapImageArea> _neededImages = [];

    private IReadOnlyList<Vector2> _questPoints = [];

    private Localizer _localizer = null!;

    private ClientSettings _settings = null!;

    private IReadOnlyList<MapPlacedSpawnArea> _shownSpawnAreas = [];

    private int _playerLevel;

    private Vector2? _hoverPoint;

    private MapPlacedSpawnArea? _spawnAreaHover;

    private object? _tipContent;

    private IContentSource? _source;

    private Vector2I _mapSize;

    private MapViewModel? _view;

    private MapImageSource? _imageSource;

    private IReadOnlyList<float> _scales = [];

    private int _scaleIndex;

    private bool _isFollowing;

    private Vector2? _pressPosition;

    private bool _isDragging;

    private ResizeStart? _resizeStart;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void MapClickedEventHandler(Vector2 mapPoint);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Control Map { get; set; } = null!;

    [Export] public Control Images { get; set; } = null!;

    [Export] public MapMarkerLayer Markers { get; set; } = null!;

    [Export] public MapAreaLabelLayer AreaLabels { get; set; } = null!;

    [Export] public Control Tip { get; set; } = null!;

    [Export] public Label TipTitle { get; set; } = null!;

    [Export] public Label TipText { get; set; } = null!;

    [Export] public Label TipHeading { get; set; } = null!;

    [Export] public Container TipMonsters { get; set; } = null!;

    [Export] public Control Coordinates { get; set; } = null!;

    [Export] public Label CoordinatesText { get; set; } = null!;

    [Export] public Button ZoomOutButton { get; set; } = null!;

    [Export] public Button ZoomInButton { get; set; } = null!;

    [Export] public Button LayersButton { get; set; } = null!;

    [Export] public Control Layers { get; set; } = null!;

    [Export] public CheckBox AreaNamesCheckBox { get; set; } = null!;

    [Export] public CheckBox FarNpcsCheckBox { get; set; } = null!;

    [Export] public CheckBox MonsterAreasCheckBox { get; set; } = null!;

    [Export] public Control RightEdge { get; set; } = null!;

    [Export] public Control BottomEdge { get; set; } = null!;

    [Export] public Control Corner { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        ZoomOutButton.Pressed += () => Zoom(-1);
        ZoomInButton.Pressed += () => Zoom(1);
        LayersButton.Pressed += () => SetLayersOpen(!Layers.Visible);
        AreaNamesCheckBox.Toggled += isPressed => HandleLayerToggled(MapLayer.AreaNames, isPressed);
        FarNpcsCheckBox.Toggled += isPressed => HandleLayerToggled(MapLayer.FarNpcs, isPressed);
        MonsterAreasCheckBox.Toggled += isPressed => HandleLayerToggled(MapLayer.MonsterAreas, isPressed);
        Map.GuiInput += HandleMapInput;
        Map.MouseExited += () => SetHoverPoint(null);
        Images.Draw += DrawImages;
        RightEdge.GuiInput += received => HandleEdgeInput(RightEdge, received, new Vector2(1f, 0f));
        BottomEdge.GuiInput += received => HandleEdgeInput(BottomEdge, received, new Vector2(0f, 1f));
        Corner.GuiInput += received => HandleEdgeInput(Corner, received, Vector2.One);
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                ResetView();
            }
            else
            {
                ClearView();
            }
        };
    }

    public override void _ExitTree()
    {
        _imageSource?.Dispose();
    }

    public void Setup(Localizer localizer, ClientSettings settings)
    {
        _localizer = localizer;
        _settings = settings;

        AreaNamesCheckBox.SetPressedNoSignal(settings.MapLayers.Contains(MapLayer.AreaNames));
        FarNpcsCheckBox.SetPressedNoSignal(settings.MapLayers.Contains(MapLayer.FarNpcs));
        MonsterAreasCheckBox.SetPressedNoSignal(settings.MapLayers.Contains(MapLayer.MonsterAreas));
    }

    public void SetPlaces(IReadOnlyList<MapAreaLabel> areaLabels, IReadOnlyList<NpcEntry> npcs,
        IReadOnlyList<MapSpawnArea> spawnAreas)
    {
        _view?.AreaLabels = areaLabels;
        _view?.Npcs = npcs;
        _view?.SpawnAreas = spawnAreas;
    }

    public void SetQuestPoints(IReadOnlyList<Vector2> questPoints)
    {
        _questPoints = questPoints;
        _view?.QuestPoints = questPoints;
    }

    public void ChangeMap(MapImages images, IContentSource source, Vector2I mapSize, string mapName)
    {
        _view = new MapViewModel(images, mapSize)
        {
            QuestPoints = _questPoints, Layers = _settings.MapLayers
        };
        _source = source;
        _mapSize = mapSize;
        Note = mapName;

        if (Visible)
        {
            ClearView();
            ResetView();
        }
    }

    public void UpdatePlayer(MapPlayer player, IEnumerable<MapCharacter> characters, Vector2? walkTarget)
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        if (_isFollowing)
        {
            _view.Centre = player.Position;
            _view.ClampCentre();
        }

        if (player.Level != _playerLevel)
        {
            _playerLevel = player.Level;
            _tipContent = null;
        }

        _neededImages = _view.FindImagesOverOverview(DetailScale);
        _imageSource.Keep(_neededImages);
        Markers.SetMarkers(_view.PlaceMarkers(player, characters, walkTarget));
        AreaLabels.SetLabels(_view.PlaceAreaLabels());
        _shownSpawnAreas = _view.PlaceSpawnAreas(_playerLevel);
        UpdateHover();
        Images.QueueRedraw();
        Markers.Offset = AreaLabels.Offset = _view.SubpixelOffset;
    }

    private void SetLayersOpen(bool isShown)
    {
        Layers.Visible = isShown;
        LayersButton.ThemeTypeVariation =
            isShown ? MapWindowStyle.ToggledLayersButton : MapWindowStyle.LayersButton;
    }

    private void HandleLayerToggled(MapLayer layer, bool isPressed)
    {
        if (isPressed)
        {
            _settings.AddMapLayer(layer);
        }
        else
        {
            _settings.RemoveMapLayer(layer);
        }
    }

    private void ResetView()
    {
        if (_view == null || _source == null)
        {
            return;
        }

        ResizeMapControl(Map.CustomMinimumSize);

        _view.Centre = (Vector2)_mapSize / 2f;
        _view.Size = Map.CustomMinimumSize;
        _scales = _view.ListScales(LargestScale);
        _scaleIndex = Math.Max(0, _scales.Count(scale => scale <= OpenScale) - 1);
        _view.Scale = _scales[_scaleIndex];
        _isFollowing = true;
        _imageSource = new MapImageSource(_source);
        _imageSource.ImageLoaded += Images.QueueRedraw;

        UpdateZoomButtons();
    }

    private void ResizeMapControl(Vector2 size)
    {
        var frame = GetCombinedMinimumSize() - Map.CustomMinimumSize;
        var largest = (GetParentAreaSize() - Position - frame).Max(SmallestMapControlSize);

        Map.CustomMinimumSize = size.Clamp(SmallestMapControlSize, largest);
        ResetSize();
        PlaceAt(Position);
    }

    private void HandleEdgeInput(Control edge, InputEvent received, Vector2 axes)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _resizeStart = button.Pressed ? new ResizeStart(Map.CustomMinimumSize, GetGlobalMousePosition()) : null;
            edge.AcceptEvent();
        }
        else if (received is InputEventMouseMotion && _resizeStart is { } start)
        {
            ResizeMapControl(start.MapControlSize + ((GetGlobalMousePosition() - start.MousePosition) * axes));
            ResizeView();
            edge.AcceptEvent();
        }
    }

    private void ResizeView()
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        var isFullMap = _scaleIndex == 0;
        var scale = _view.Scale;

        _view.Size = Map.CustomMinimumSize;
        _scales = _view.ListScales(LargestScale);
        _view.Scale = isFullMap ? _scales[0] : Math.Clamp(scale, _scales[0], LargestScale);
        _scaleIndex = FindNearestScaleIndex(_view.Scale);
        _view.ClampCentre();

        UpdateZoomButtons();
    }

    private int FindNearestScaleIndex(float scale)
    {
        var nearest = 0;

        for (var index = 1; index < _scales.Count; index++)
        {
            if (Math.Abs(Math.Log(_scales[index] / scale)) < Math.Abs(Math.Log(_scales[nearest] / scale)))
            {
                nearest = index;
            }
        }

        return nearest;
    }

    private void ClearView()
    {
        _imageSource?.Dispose();
        _imageSource = null;
        _neededImages = [];
        _pressPosition = null;
        _isDragging = false;
        _resizeStart = null;
        _shownSpawnAreas = [];

        SetLayersOpen(false);
        Markers.SetMarkers([]);
        AreaLabels.SetLabels([]);
        SetHoverPoint(null);
    }

    private void HandleMapInput(InputEvent received)
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        switch (received)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                Map.AcceptEvent();

                if (wheel.Pressed)
                {
                    Zoom(wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
                }

                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                Map.AcceptEvent();

                if (button.Pressed && Layers.Visible)
                {
                    SetLayersOpen(false);

                    return;
                }

                PressOrRelease(button);
                break;
            case InputEventMouseMotion motion:
                Drag(motion);
                ShowCoordinates(motion.Position);
                break;
        }
    }

    private void PressOrRelease(InputEventMouseButton button)
    {
        if (button.Pressed)
        {
            _pressPosition = button.Position;

            return;
        }

        var mapPoint = _view!.FindClickTarget(button.Position);

        if (_pressPosition != null && !_isDragging && _view.Contains(mapPoint))
        {
            EmitSignal(SignalName.MapClicked, mapPoint);
        }

        _pressPosition = null;
        _isDragging = false;
        Map.MouseDefaultCursorShape = CursorShape.Arrow;
    }

    private void Drag(InputEventMouseMotion motion)
    {
        if (_pressPosition is not { } pressPosition)
        {
            return;
        }

        if (!_isDragging && motion.Position.DistanceTo(pressPosition) >= DragDistance)
        {
            _isDragging = true;
            _isFollowing = false;
            Map.MouseDefaultCursorShape = CursorShape.Move;
        }

        if (_isDragging)
        {
            Map.AcceptEvent();
            _view!.Centre -= motion.Relative / _view.Scale;
            _view.ClampCentre();
        }
    }

    private void ShowCoordinates(Vector2 viewPoint)
    {
        var mapPoint = _view!.ToMapPoint(viewPoint);

        if (!new Rect2(Vector2.Zero, Map.Size).HasPoint(viewPoint) || !_view.Contains(mapPoint))
        {
            SetHoverPoint(null);

            return;
        }

        CoordinatesText.Text = string.Create(CultureInfo.InvariantCulture,
            $"{Mathf.RoundToInt(mapPoint.X)}, {Mathf.RoundToInt(mapPoint.Y)}");
        SetHoverPoint(viewPoint);
    }

    private void SetHoverPoint(Vector2? viewPoint)
    {
        _hoverPoint = viewPoint;
        Coordinates.Visible = viewPoint != null;
        UpdateHover();
    }

    private void UpdateHover()
    {
        var point = _isDragging ? null : _hoverPoint;
        var npc = _view != null && point != null ? _view.FindNpcAt(point.Value) : null;
        var spawnAreaHover = _view != null && point != null && npc == null
            ? _view.FindSpawnArea(point.Value, _playerLevel)
            : null;

        if (spawnAreaHover != _spawnAreaHover)
        {
            _spawnAreaHover = spawnAreaHover;
            Images.QueueRedraw();
        }

        if (npc?.Name is { } name)
        {
            FillNpcTip(name);
        }
        else if (spawnAreaHover != null)
        {
            FillMonsterTip(spawnAreaHover.Monsters);
        }
        else
        {
            _tipContent = null;
            Tip.Hide();

            return;
        }

        var largest = (Map.Size - Tip.Size - TipInset).Max(TipInset);

        Tip.Position = (_hoverPoint!.Value + TipOffset).Clamp(TipInset, largest);
        Tip.Show();
    }

    private void FillNpcTip(string fullName)
    {
        if (Equals(fullName, _tipContent))
        {
            return;
        }

        var name = NpcFullName.Parse(fullName);

        _tipContent = fullName;
        TipTitle.Text = name.Name;
        TipText.Text = name.Role;
        TipTitle.Show();
        TipText.Visible = name.Role.Length > 0;
        TipHeading.Hide();
        TipMonsters.Hide();
        Tip.ResetSize();
    }

    private void FillMonsterTip(IReadOnlyList<MapMonster> monsters)
    {
        if (ReferenceEquals(monsters, _tipContent))
        {
            return;
        }

        _tipContent = monsters;

        foreach (var row in TipMonsters.GetChildren())
        {
            TipMonsters.RemoveChild(row);
            row.QueueFree();
        }

        foreach (var monster in monsters)
        {
            TipMonsters.AddChild(CreateMonsterRow(monster));
        }

        TipTitle.Hide();
        TipText.Hide();
        TipHeading.Show();
        TipMonsters.Show();
        Tip.ResetSize();
    }

    private HBoxContainer CreateMonsterRow(MapMonster monster)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var name = new Label
        {
            Text = monster.Name,
            ThemeTypeVariation = MapWindowStyle.TipText,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        var level = new Label
        {
            Text = _localizer.Text(MonsterLevelKey, new Dictionary<string, object> { ["level"] = monster.Level }),
            ThemeTypeVariation = MapWindowStyle.TipLevel
        };
        var colorName = MapWindowStyle.SelectLevelColorName(
            Nameplate.SelectLevelColor(monster.Level - _playerLevel));

        row.AddThemeConstantOverride("separation", TipLevelSeparation);
        level.AddThemeColorOverride(FontColorName, Tip.GetThemeColor(colorName, MapWindowStyle.TipLevel));
        row.AddChild(name);
        row.AddChild(level);

        return row;
    }

    private void Zoom(int step)
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        _scaleIndex = Math.Clamp(_scaleIndex + step, 0, _scales.Count - 1);
        _view.Scale = _scales[_scaleIndex];
        _view.ClampCentre();

        UpdateZoomButtons();
    }

    private void UpdateZoomButtons()
    {
        ZoomOutButton.Disabled = _scaleIndex == 0;
        ZoomInButton.Disabled = _scaleIndex == _scales.Count - 1;
    }

    private void DrawImages()
    {
        if (_imageSource == null || _view == null)
        {
            return;
        }

        Images.DrawSetTransform(_view.SubpixelOffset);

        foreach (var area in _neededImages)
        {
            if (_imageSource.Find(area.Path) is { } texture)
            {
                Images.DrawTextureRect(texture, area.Rect, tile: false);
            }
        }

        foreach (var spawnArea in _shownSpawnAreas)
        {
            if (spawnArea == _spawnAreaHover)
            {
                continue;
            }

            var color = FindLevelColor(spawnArea);

            Images.DrawRect(spawnArea.Rect, color with { A = color.A * FaintSpawnAreaFill });
            Images.DrawRect(spawnArea.Rect, color with { A = color.A * FaintSpawnAreaBorder }, filled: false,
                width: FaintSpawnAreaBorderWidth);
        }

        if (_spawnAreaHover is { } hover)
        {
            var color = FindLevelColor(hover);

            Images.DrawRect(hover.Rect, color with { A = color.A * SpawnAreaFill });
            Images.DrawRect(hover.Rect, color, filled: false, width: SpawnAreaBorderWidth);
        }
    }

    private Color FindLevelColor(MapPlacedSpawnArea spawnArea)
    {
        return Images.GetThemeColor(MapWindowStyle.SelectLevelColorName(spawnArea.Color), MapWindowStyle.Map);
    }

    private record ResizeStart(Vector2 MapControlSize, Vector2 MousePosition);
}
