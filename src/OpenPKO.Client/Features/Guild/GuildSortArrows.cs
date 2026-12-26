using Godot;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildSortArrows : Control
{
    private static readonly Vector2 Box = new Vector2(8f, 12f);

    private static readonly Vector2[] Up = [new(4f, 0.5f), new(7.5f, 4.5f), new(0.5f, 4.5f)];

    private static readonly Vector2[] Down = [new(4f, 11.5f), new(0.5f, 7.5f), new(7.5f, 7.5f)];

    private bool? _isDescending;

    public bool? IsDescending
    {
        get => _isDescending;
        set
        {
            if (value == _isDescending)
            {
                return;
            }

            _isDescending = value;

            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var scale = Size / Box;
        var sorted = GetThemeColor(GuildWindowStyle.SortedArrowColorName);
        var unsorted = GetThemeColor(GuildWindowStyle.UnsortedArrowColorName);

        DrawColoredPolygon(ScalePoints(Up, scale), IsDescending == false ? sorted : unsorted);
        DrawColoredPolygon(ScalePoints(Down, scale), IsDescending == true ? sorted : unsorted);
    }

    private static Vector2[] ScalePoints(Vector2[] points, Vector2 scale)
    {
        var scaled = new Vector2[points.Length];

        for (var index = 0; index < points.Length; index++)
        {
            scaled[index] = points[index] * scale;
        }

        return scaled;
    }
}
