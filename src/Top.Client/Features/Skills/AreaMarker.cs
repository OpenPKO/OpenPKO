using Godot;
using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering;

namespace Top.Client.Features.Skills;

public partial class AreaMarker : Decal
{
    private const int BytesPerPixel = 4;

    private MarkerLook? _look;

    [Export] public float PixelsPerMeter { get; set; } = 32f;

    [Export] public int MaximumTextureSize { get; set; } = 1024;

    [Export] public float EdgeWidth { get; set; } = 0.1f;

    [Export] public float ProjectionHeight { get; set; } = 6f;

    public PlacedArea? Area { get; private set; }

    public bool IsHelpful { get; private set; }

    public override void _Ready()
    {
        CullMask = RenderLayers.DecalTargets;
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
            TextureAlbedo = BuildTexture(look, bounds);
            Size = new Vector3(bounds.Size.X, ProjectionHeight, bounds.Size.Y);
        }

        var centre = area.Origin + (area.Direction * bounds.GetCenter().X);

        Position = MapSpace.ToWorld(centre.X, centre.Y,
            Mathf.Max(grid.HeightAt(centre.X, centre.Y), grid.GroundHeightAt(centre.X, centre.Y)));
        Rotation = new Vector3(0f, Mathf.Atan2(-area.Direction.Y, area.Direction.X), 0f);
        Area = area;
        IsHelpful = isHelpful;

        Show();
    }

    public void Clear()
    {
        Area = null;

        Hide();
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
}
