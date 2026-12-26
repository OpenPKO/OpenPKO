using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class LevelHexagon : Control
{
    private const float CornerFraction = 0.2f;

    public override void _Draw()
    {
        var outer = new Rect2(Vector2.Zero, Size);
        var inner = outer.Grow(-GetThemeConstant(LevelHexagonStyle.BorderWidthName));

        if (inner.Size.X <= 0f || inner.Size.Y <= 0f)
        {
            return;
        }

        DrawColoredPolygon(BuildHexagon(outer), GetThemeColor(LevelHexagonStyle.BorderName));
        DrawColoredPolygon(BuildHexagon(inner), GetThemeColor(LevelHexagonStyle.FillName));
    }

    private static Vector2[] BuildHexagon(Rect2 area)
    {
        var corner = area.Size.X * CornerFraction;
        var middle = area.Position.Y + (area.Size.Y / 2f);

        return
        [
            new Vector2(area.Position.X + corner, area.Position.Y),
            new Vector2(area.End.X - corner, area.Position.Y),
            new Vector2(area.End.X, middle),
            new Vector2(area.End.X - corner, area.End.Y),
            new Vector2(area.Position.X + corner, area.End.Y),
            new Vector2(area.Position.X, middle)
        ];
    }
}
