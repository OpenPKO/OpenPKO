using Godot;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildOnlineIndicator : Control
{
    private const float RingWidth = 1.5f;

    private bool _isOnline;

    public bool IsOnline
    {
        get => _isOnline;
        set
        {
            if (value == _isOnline)
            {
                return;
            }

            _isOnline = value;

            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var centre = Size / 2f;
        var radius = Mathf.Min(Size.X, Size.Y) / 2f;

        if (IsOnline)
        {
            DrawCircle(centre, radius, GetThemeColor(GuildWindowStyle.OnlineColorName), true, -1f, true);
        }
        else
        {
            DrawCircle(centre, radius - RingWidth / 2f, GetThemeColor(GuildWindowStyle.OfflineColorName), false,
                RingWidth, true);
        }
    }
}
