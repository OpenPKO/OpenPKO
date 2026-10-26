using System.Linq;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateLeaderMark : Control
{
    private const float OutlineWidth = 1.1f;

    private const float JewelRadius = 1.1f;

    private static readonly Vector2 JewelCentre = new(6.6f, 7.4f);

    private static readonly Vector2 ShadowOffset = new(0f, 1f);

    private static readonly Vector2[] Crown =
    [
        new(1.2f, 9.6f), new(1.2f, 3.1f), new(4.3f, 5.8f), new(6.6f, 1.2f), new(8.9f, 5.8f), new(12f, 3.1f),
        new(12f, 9.6f)
    ];

    private static readonly Vector2[] CrownShadow = Crown.Select(point => point + ShadowOffset).ToArray();

    private static readonly Vector2[] CrownOutline = [..Crown, Crown[0]];

    private static readonly Vector2[] CrownShadowOutline = [..CrownShadow, CrownShadow[0]];

    public override void _Draw()
    {
        var shadow = GetThemeColor(NameplateStyle.ShadowName);

        DrawColoredPolygon(CrownShadow, shadow);
        DrawPolyline(CrownShadowOutline, shadow, 1f, true);
        DrawColoredPolygon(Crown, GetThemeColor(NameplateStyle.FillName));
        DrawPolyline(CrownOutline, GetThemeColor(NameplateStyle.OutlineName), OutlineWidth, true);
        DrawCircle(JewelCentre, JewelRadius, GetThemeColor(NameplateStyle.JewelName), antialiased: true);
    }
}
