using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Content;

namespace OpenPKO.Client.Features.Maps.Views;

public partial class Minimap : Control
{
    private const int DefaultZoom = 0;

    private const float ImageMargin = 32f;

    private const string ClockFormat = "HH:mm";

    private static readonly float[] ZoomLevels = [96f, 192f, 384f];

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName PointsKey = "points";

    private MapViewModel? _view;

    private MapImageSource? _imageSource;

    private DestinationLookup? _destinations;

    private IReadOnlyList<Vector2> _questPoints = [];

    private int _zoom = DefaultZoom;

    private Vector2I? _tile;

    private Vector2I? _coordinates;

    [Signal]
    public delegate void MapClickedEventHandler(Vector2 mapPoint);

    [Export] public Control Map { get; set; } = null!;

    [Export] public Control Images { get; set; } = null!;

    [Export] public MapMarkerLayer Markers { get; set; } = null!;

    [Export] public Label Clock { get; set; } = null!;

    [Export] public Label Coordinates { get; set; } = null!;

    [Export] public Label Place { get; set; } = null!;

    [Export] public Control North { get; set; } = null!;

    [Export] public Label NorthText { get; set; } = null!;

    public override void _Ready()
    {
        Map.GuiInput += HandleMapInput;
        Images.Draw += DrawImages;
        NorthText.Resized += CentreNorthText;
        NorthText.ThemeChanged += CentreNorthText;

        CentreNorthText();
    }

    public override void _Process(double delta)
    {
        var clock = DateTime.Now.ToString(ClockFormat, CultureInfo.InvariantCulture);

        if (Clock.Text != clock)
        {
            Clock.Text = clock;
        }
    }

    public override void _ExitTree()
    {
        _imageSource?.Dispose();
    }

    public void ChangeMap(MapImages images, IContentSource source, Vector2I mapSize, DestinationLookup destinations)
    {
        _imageSource?.Dispose();
        _imageSource = new MapImageSource(source);
        _imageSource.ImageLoaded += Images.QueueRedraw;
        _view = new MapViewModel(images, mapSize)
        {
            Across = ZoomLevels[_zoom], Size = Map.Size, QuestPoints = _questPoints
        };
        _destinations = destinations;
        _tile = null;
        _coordinates = null;
    }

    public void SetQuestPoints(IReadOnlyList<Vector2> questPoints)
    {
        _questPoints = questPoints;

        if (_view != null)
        {
            _view.QuestPoints = questPoints;
        }
    }

    public void UpdatePlayer(MapPlayer player, IEnumerable<MapCharacter> characters, Vector2? walkTarget,
        float cameraYaw)
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        _view.Centre = player.Position;
        _imageSource.Keep(_view.FindImages(ImageMargin));

        Markers.SetMarkers(_view.PlaceMarkers(player, characters, walkTarget, cameraYaw));
        Images.QueueRedraw();
        Markers.Offset = _view.SubpixelOffset;

        SetPlace(player.Position);
        SetCoordinates(player.Position);
    }

    private void SetPlace(Vector2 mapPoint)
    {
        var tile = new Vector2I((int)Math.Floor(mapPoint.X), (int)Math.Floor(mapPoint.Y));

        if (tile != _tile && _destinations != null)
        {
            _tile = tile;
            Place.Text = _destinations.FindAt(mapPoint).Title;
        }
    }

    private void SetCoordinates(Vector2 mapPoint)
    {
        var coordinates = new Vector2I(Mathf.RoundToInt(mapPoint.X), Mathf.RoundToInt(mapPoint.Y));

        if (coordinates != _coordinates)
        {
            _coordinates = coordinates;
            Coordinates.Text = string.Create(CultureInfo.InvariantCulture, $"{coordinates.X}, {coordinates.Y}");
        }
    }

    private void HandleMapInput(InputEvent received)
    {
        if (TakeWheel(received) || _view == null
            || received is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            return;
        }

        Map.AcceptEvent();
        EmitSignal(SignalName.MapClicked, _view.FindClickTarget(click.Position));
    }

    private bool TakeWheel(InputEvent received)
    {
        if (_view == null || received is not InputEventMouseButton
            {
                ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown
            } wheel)
        {
            return false;
        }

        Map.AcceptEvent();

        if (wheel.Pressed)
        {
            Zoom(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
        }

        return true;
    }

    private void Zoom(int step)
    {
        _zoom = Math.Clamp(_zoom + step, 0, ZoomLevels.Length - 1);
        _view!.Across = ZoomLevels[_zoom];
    }

    private void CentreNorthText()
    {
        var font = NorthText.GetThemeFont(FontName);
        var fontSize = NorthText.GetThemeFontSize(FontSizeName);
        var ink = MeasureInk(font, fontSize, NorthText.Text);

        NorthText.Position = new Vector2((North.Size.X / 2f) - ink.GetCenter().X,
            (North.Size.Y / 2f) - ink.GetCenter().Y - font.GetAscent(fontSize));
    }

    private static Rect2 MeasureInk(Font font, int fontSize, string text)
    {
        var textServer = TextServerManager.GetPrimaryInterface();
        var fontRid = font.GetRids()[0];
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = new Vector2(float.MinValue, float.MinValue);
        var pen = 0f;

        foreach (var character in text)
        {
            var glyph = textServer.FontGetGlyphIndex(fontRid, fontSize, character, 0);

            foreach (var point in textServer.FontGetGlyphContours(fontRid, fontSize, glyph)[PointsKey]
                         .AsVector3Array())
            {
                var inkPoint = new Vector2(pen + point.X, point.Y);

                low = low.Min(inkPoint);
                high = high.Max(inkPoint);
            }

            pen += font.GetCharSize(character, fontSize).X;
        }

        return low.X > high.X ? new Rect2() : new Rect2(low, high - low);
    }

    private void DrawImages()
    {
        if (_view == null || _imageSource == null)
        {
            return;
        }

        Images.DrawSetTransform(_view.SubpixelOffset);

        foreach (var area in _view.FindImages())
        {
            if (_imageSource.Find(area.Path) is { } texture)
            {
                Images.DrawTextureRect(texture, area.Rect, tile: false);
            }
        }
    }
}
