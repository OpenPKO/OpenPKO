using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Characters;

public partial class NameplateLeaderMark : Control
{
    private const float OutlineWidth = 1.3f;

    private static readonly MarkOutline Banner = new MarkOutline(new Vector2(11f, 12f),
        [new(1.2f, 1.2f), new(9.8f, 1.2f), new(9.8f, 10.8f), new(5.5f, 7.6f), new(1.2f, 10.8f)]);

    private static readonly MarkOutline Crown = new MarkOutline(new Vector2(13f, 11f),
    [
        new(1.2f, 9.6f), new(1.2f, 3.1f), new(4.3f, 5.8f), new(6.6f, 1.2f), new(8.9f, 5.8f), new(12f, 3.1f),
        new(12f, 9.6f)
    ]);

    private NameplateMarkShape _shape;

    [Export]
    public NameplateMarkShape Shape
    {
        get => _shape;
        set
        {
            _shape = value;

            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var outline = Shape == NameplateMarkShape.Crown ? Crown : Banner;
        var scale = Size / outline.Box;
        var points = outline.Points.Select(point => point * scale).ToArray();

        DrawColoredPolygon(points, GetThemeColor(NameplateStyle.FillName));
        DrawPolyline([.. points, points[0]], GetThemeColor(NameplateStyle.OutlineName), OutlineWidth * scale.X, true);
    }

    private record MarkOutline(Vector2 Box, Vector2[] Points);
}
