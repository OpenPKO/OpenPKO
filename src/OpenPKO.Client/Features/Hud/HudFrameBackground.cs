using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class HudFrameBackground : Control
{
    private static readonly Color[] UntintedColors = [Colors.White];

    public override void _Draw()
    {
        var size = Size;

        if (size.X <= 0f || size.Y <= 0f)
        {
            return;
        }

        var bottom = size.X * GetThemeConstant(HudFrameBackgroundStyle.BottomPercentName) / 100f;
        Vector2[] points = [Vector2.Zero, new Vector2(size.X, 0f), new Vector2(bottom, size.Y), new Vector2(0f, size.Y)];
        var uvs = new Vector2[points.Length];

        for (var index = 0; index < points.Length; index++)
        {
            uvs[index] = new Vector2(points[index].X / size.X, 0.5f);
        }

        DrawPolygon(points, UntintedColors, uvs, GetThemeIcon(HudFrameBackgroundStyle.GradientName));

        var edgeWidth = GetThemeConstant(HudFrameBackgroundStyle.EdgeWidthName);

        if (edgeWidth > 0)
        {
            DrawRect(new Rect2(0f, 0f, edgeWidth, size.Y), GetThemeColor(HudFrameBackgroundStyle.EdgeName));
        }
    }
}
