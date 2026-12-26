using Godot;

namespace OpenPKO.Client.Features.Hotbars;

public partial class HotbarPageArrow : Button
{
    private static readonly Vector2 ArrowSize = new(10f, 7f);

    [Export] public bool PointsUp { get; set; }

    public override void _Draw()
    {
        var left = (Size - ArrowSize) / 2f;
        var right = left + new Vector2(ArrowSize.X, 0f);
        var tip = left + new Vector2(ArrowSize.X / 2f, ArrowSize.Y);
        Vector2[] arrow = PointsUp
            ? [left + new Vector2(0f, ArrowSize.Y), right + new Vector2(0f, ArrowSize.Y), left with { X = tip.X }]
            : [left, right, tip];

        DrawColoredPolygon(arrow,
            GetThemeColor(Disabled ? HotbarViewStyle.DisabledArrowColorName : HotbarViewStyle.ArrowColorName));
    }
}
