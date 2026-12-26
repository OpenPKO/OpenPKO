using Godot;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;

namespace OpenPKO.Client.Features.Characters;

public partial class Mount : Node3D, IFollowedObject
{
    private const uint PelvisDummy = 3;

    private const string BodyName = "Body";

    private Character _rider = null!;

    private CharacterBody _body = null!;

    private EffectRenderer _effectRenderer = null!;

    private AttachedEffectPlayer _attachedEffectPlayer = null!;

    public MountSeat Seat { get; private set; } = null!;

    public static Mount Create(Character rider, MountSeat seat, CharacterEntry entry, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, EffectRenderer effectRenderer, PositionalSound positionalSound)
    {
        var mount = new Mount
        {
            Name = nameof(Mount),
            Seat = seat,
            _rider = rider,
            _effectRenderer = effectRenderer,
            _body = CharacterBody.Load(entry, look: null, modelFactory, rigTable, itemTable, holdsItems: false),
        };

        var soundPlayer = new CharacterSoundPlayer(entry.Sounds, positionalSound);

        mount._body.Root.Name = BodyName;
        mount._body.AnimationEvent += (_, name) =>
            soundPlayer.PlayAnimationEventSound(name, rider.Motion.MapPosition);
        mount._attachedEffectPlayer = new AttachedEffectPlayer(effectRenderer, mount, entry.Effects.AttachedEffectIds);
        mount.AddChild(mount._body.Root);

        return mount;
    }

    public override void _EnterTree()
    {
        FollowVisibility();
    }

    public override void _ExitTree()
    {
        _attachedEffectPlayer.Stop();
        _effectRenderer.Manager.Unlink(this);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && IsInsideTree())
        {
            FollowVisibility();
        }
    }

    public override void _Process(double delta)
    {
        SeatRider();
    }

    public void PlayAction(int action, float blend, float speed)
    {
        _body.PlayAction(action, PlayMode.Loop, blend, speed);
    }

    public void ChangeShadowCast(bool castsShadow)
    {
        _body.ChangeShadowCast(castsShadow);
    }

    public void SetHighlighted(bool isHighlighted)
    {
        _body.SetHighlighted(isHighlighted);
    }

    public void ChangeRunning(bool isRunning)
    {
        _attachedEffectPlayer.ChangeRunning(isRunning);
    }

    public void SeatRider()
    {
        var boneHeight = _body.FindDummyPosition((uint)Seat.BoneId)?.Y ?? 0f;
        var rideHeight = Seat.MeasureRideHeight(boneHeight);

        Position = Seat.MeasureMountPosition(_rider.FindDummyPosition(PelvisDummy) ?? Vector3.Zero, rideHeight);
        _rider.RideHeight = rideHeight;
    }

    public Transform3D GetBodyTransform()
    {
        return _body.Root.CachedGlobalTransform;
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        return _body.GetDummyTransform(dummyId);
    }

    private void FollowVisibility()
    {
        SetProcess(Visible);

        if (Visible)
        {
            _attachedEffectPlayer.Start();
        }
        else
        {
            _attachedEffectPlayer.Stop();
        }
    }
}
