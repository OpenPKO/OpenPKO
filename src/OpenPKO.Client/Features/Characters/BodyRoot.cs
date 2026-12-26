using Godot;

namespace OpenPKO.Client.Features.Characters;

public partial class BodyRoot : Node3D
{
    private readonly object _globalTransformLock = new object();

    private Transform3D _globalTransform = Transform3D.Identity;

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
                _playback?.Start();
            }
        }
    }

    public Transform3D CachedGlobalTransform
    {
        get
        {
            lock (_globalTransformLock)
            {
                return _globalTransform;
            }
        }
    }

    public override void _Notification(int what)
    {
        switch ((long)what)
        {
            case NotificationEnterTree:
                SetNotifyTransform(true);
                CacheGlobalTransform();
                Playback?.Start();

                break;
            case NotificationTransformChanged:
                CacheGlobalTransform();

                break;
            case NotificationExitTree:
                Playback?.Stop();

                break;
        }
    }

    private void CacheGlobalTransform()
    {
        var globalTransform = GlobalTransform;

        lock (_globalTransformLock)
        {
            _globalTransform = globalTransform;
        }
    }
}
