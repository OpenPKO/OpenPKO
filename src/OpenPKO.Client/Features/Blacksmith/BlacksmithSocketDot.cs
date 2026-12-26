using Godot;

namespace OpenPKO.Client.Features.Blacksmith;

public partial class BlacksmithSocketDot : Control
{
    private const float Diameter = 11f;

    private const float RingWidth = 2f;

    private Color? _gemColor;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Diameter, Diameter);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        ThemeTypeVariation = BlacksmithWindowStyle.SocketDot;
    }

    public void SetGem(Color? gemColor)
    {
        _gemColor = gemColor;

        QueueRedraw();
    }

    public override void _Draw()
    {
        var centre = Size / 2f;

        if (_gemColor is { } color)
        {
            DrawCircle(centre, Diameter / 2f, color, true, -1f, true);

            return;
        }

        DrawCircle(centre, (Diameter - RingWidth) / 2f, GetThemeColor(BlacksmithWindowStyle.SocketRingColorName),
            false, RingWidth, true);
    }
}
