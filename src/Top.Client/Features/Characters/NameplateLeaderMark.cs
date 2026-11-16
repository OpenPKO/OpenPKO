using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateLeaderMark : Control
{
    private const float OutlineWidth = 1.1f;

    private static readonly Vector2[] Crown =
    [
        new(1f, 7.85f), new(1f, 2.55f), new(3.65f, 4.75f), new(5.6f, 1f), new(7.55f, 4.75f), new(10.15f, 2.55f),
        new(10.15f, 7.85f)
    ];

    private static readonly Vector2[] CrownOutline = [..Crown, Crown[0]];

    public override void _Draw()
    {
        DrawColoredPolygon(Crown, GetThemeColor(NameplateStyle.FillName));
        DrawPolyline(CrownOutline, GetThemeColor(NameplateStyle.OutlineName), OutlineWidth, true);
    }
}
