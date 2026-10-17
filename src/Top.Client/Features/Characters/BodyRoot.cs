using Godot;

namespace Top.Client.Features.Characters;

public partial class BodyRoot : Node3D
{
    private BakedPlayback? _playback;

    public BakedPlayback? Playback
    {
        get => _playback;
        set
        {
            _playback?.Stop();
            _playback = value;

            if (IsInsideTree())
            {
                _playback?.Start(GlobalTransform);
            }
        }
    }

    public override void _Notification(int what)
    {
        switch ((long)what)
        {
            case NotificationEnterTree:
                SetNotifyTransform(true);
                Playback?.Start(GlobalTransform);

                break;
            case NotificationTransformChanged:
                Playback?.Move(GlobalTransform);

                break;
            case NotificationExitTree:
                Playback?.Stop();

                break;
        }
    }
}
