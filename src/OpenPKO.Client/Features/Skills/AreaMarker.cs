using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering;

namespace OpenPKO.Client.Features.Skills;

public partial class AreaMarker : MeshInstance3D
{
    private const int BytesPerPixel = 4;

    private readonly GroundSheetMesh _mesh = new();

    private readonly StandardMaterial3D _material = new()
    {
        RenderPriority = 1,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        TextureRepeat = false
    };

    private MarkerLook? _look;

    private MarkerPlace? _place;

    [Export] public float PixelsPerMeter { get; set; } = 32f;

    [Export] public int MaximumTextureSize { get; set; } = 1024;

    [Export] public float EdgeWidth { get; set; } = 0.1f;

    [Export] public float CellSize { get; set; } = 0.25f;

    [Export] public int MaximumCellCount { get; set; } = 64;

    [Export] public float GroundOffset { get; set; } = 0.05f;

    public PlacedArea? Area { get; private set; }

    public bool IsHelpful { get; private set; }

    public override void _Ready()
    {
        Mesh = _mesh.Mesh;
        MaterialOverride = _material;
        CastShadow = ShadowCastingSetting.Off;
        Layers = RenderLayers.Effects;
    }

    public void ShowArea(MapGrid grid, PlacedArea area, bool isHelpful)
    {
        var theme = ThemeDB.GetProjectTheme();
        var look = new MarkerLook(area.Area,
            theme.GetColor(isHelpful ? AreaMarkerStyle.HelpfulEdgeName : AreaMarkerStyle.HarmfulEdgeName,
                AreaMarkerStyle.Type),
            theme.GetColor(isHelpful ? AreaMarkerStyle.HelpfulFillName : AreaMarkerStyle.HarmfulFillName,
                AreaMarkerStyle.Type));
        var bounds = PlacedArea.MeasureBounds(area.Area);

        if (look != _look)
        {
            _look = look;
            _material.AlbedoTexture = BuildTexture(look, bounds);
        }

        Place(new MarkerPlace(grid, area), bounds);

        Area = area;
        IsHelpful = isHelpful;

        Show();
    }

    public void Clear()
    {
        Area = null;

        Hide();
    }

    private void Place(MarkerPlace place, Rect2 bounds)
    {
        if (place == _place)
        {
            return;
        }

        _place = place;

        var area = place.Area;
        var cellCount = new Vector2I(MeasureCells(bounds.Size.X), MeasureCells(bounds.Size.Y));

        _mesh.Rebuild(area.Origin + (area.Direction * bounds.GetCenter().X), bounds.Size, area.Direction, cellCount,
            point => place.Grid.SurfaceHeightAt(point) + GroundOffset);
    }

    private int MeasureCells(float meters)
    {
        return Mathf.Clamp(Mathf.CeilToInt(meters / CellSize), 1, MaximumCellCount);
    }

    private ImageTexture BuildTexture(MarkerLook look, Rect2 bounds)
    {
        var width = MeasurePixels(bounds.Size.X);
        var height = MeasurePixels(bounds.Size.Y);
        var pixelSize = Mathf.Max(bounds.Size.X / width, bounds.Size.Y / height);
        var shape = new PlacedArea(look.Area, Vector2.Zero, Vector2.Right);
        var pixels = new byte[width * height * BytesPerPixel];

        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var point = bounds.Position + new Vector2((column + 0.5f) * bounds.Size.X / width,
                    (row + 0.5f) * bounds.Size.Y / height);
                var edgeDistance = shape.MeasureEdgeDistance(point);
                var coverage = Mathf.Clamp(0.5f - (edgeDistance / pixelSize), 0f, 1f);
                var edgeWeight = Mathf.Clamp(0.5f + ((edgeDistance + EdgeWidth) / pixelSize), 0f, 1f);
                var color = look.Fill.Lerp(look.Edge, edgeWeight);
                var index = ((row * width) + column) * BytesPerPixel;

                pixels[index] = (byte)color.R8;
                pixels[index + 1] = (byte)color.G8;
                pixels[index + 2] = (byte)color.B8;
                pixels[index + 3] = (byte)Mathf.RoundToInt(color.A * coverage * 255f);
            }
        }

        var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, pixels);

        image.GenerateMipmaps();

        return ImageTexture.CreateFromImage(image);
    }

    private int MeasurePixels(float meters)
    {
        return Mathf.Clamp(Mathf.CeilToInt(meters * PixelsPerMeter), 2, MaximumTextureSize);
    }

    private record MarkerLook(CastArea Area, Color Edge, Color Fill);

    private record MarkerPlace(MapGrid Grid, PlacedArea Area);
}
