using Godot;

namespace OpenPKO.Client.UI;

public partial class CircleStyleBox : StyleBox
{
    private const int EdgeSegments = 96;

    public Color Fill { get; set; } = Colors.Transparent;

    public Color Edge { get; set; } = Colors.Transparent;

    public float EdgeWidth { get; set; }

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var center = rect.GetCenter();
        var radius = Mathf.Min(rect.Size.X, rect.Size.Y) / 2f;

        if (Fill.A > 0f)
        {
            RenderingServer.CanvasItemAddCircle(toCanvasItem, center, radius - EdgeWidth / 2f, Fill, true);
        }

        if (EdgeWidth <= 0f || Edge.A <= 0f)
        {
            return;
        }

        var edgeRadius = radius - EdgeWidth / 2f;
        var points = new Vector2[EdgeSegments + 1];

        for (var index = 0; index <= EdgeSegments; index++)
        {
            points[index] = center + Vector2.FromAngle(Mathf.Tau * index / EdgeSegments) * edgeRadius;
        }

        RenderingServer.CanvasItemAddPolyline(toCanvasItem, points, new[] { Edge }, EdgeWidth, true);
    }
}
