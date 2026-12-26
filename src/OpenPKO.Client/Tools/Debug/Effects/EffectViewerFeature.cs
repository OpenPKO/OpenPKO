using System.Linq;
using Godot;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Tools.Debug.Effects;

public class EffectViewerFeature(DebugOverlay overlay) : DebugFeature
{
    private const int NoEffect = 0;

    private static readonly Vector2I WindowPosition = new Vector2I(320, 64);

    private static readonly Vector2I WindowSize = new Vector2I(360, 560);

    private static readonly Vector3 SegmentEnd = new Vector3(0, 2, 0);

    private EffectViewerWindow? _window;

    private WorldScene? _world;

    private int _playedId = NoEffect;

    public override string DisplayName => "Effect viewer";

    public override DebugGroup Group => DebugGroup.Effects;

    public override bool IsAvailable(Node? scene)
    {
        return scene is WorldScene { Player.IsBodyShown: true };
    }

    protected override void Enable(Node? scene)
    {
        if (scene is not WorldScene world)
        {
            return;
        }

        _world = world;
        _window = new EffectViewerWindow { Position = WindowPosition, Size = WindowSize };
        _window.PlayRequested += Play;
        _window.StopRequested += StopPlayed;
        _window.CloseRequested += TurnOff;

        overlay.AddWindow(_window);

        var library = world.EffectLibrary;
        var effects = library.ListParticleEffects().Select(name => new ListedEffect(name, IsParticleEffect: true))
            .Concat(library.ListModelEffects().Select(name => new ListedEffect(name, IsParticleEffect: false)))
            .ToList();

        _window.Setup(effects, world.EffectRenderer, world.Player!.DummyIds);
    }

    protected override void Disable()
    {
        StopPlayed();

        _window?.QueueFree();
        _window = null;
        _world = null;
    }

    private void Play(ListedEffect effect)
    {
        _world!.EffectLibrary.Clear();

        if (effect.IsParticleEffect)
        {
            PlayParticleEffect(effect.Name);
        }
        else
        {
            PlayModelEffect(effect.Name);
        }
    }

    private async void PlayParticleEffect(string name)
    {
        var world = _world!;
        var effect = await world.EffectLibrary.ReadParticleEffect(name);

        if (_world != world)
        {
            return;
        }

        if (effect == null)
        {
            SetNotLoadedStatus(name);

            return;
        }

        StopPlayed();

        var emitter = FindEmitter(world);
        var manager = world.EffectRenderer.Manager;

        _playedId = _window!.SelectedDummyId is { } dummyId
            ? manager.Start(effect, FindFollowed(world), FollowMode.Bind, dummyId, loops: true)
            : manager.Start(effect, FindFollowed(world), FollowMode.None, 0, loops: true);
        manager.SetSegment(_playedId,
            new EmitterSegment(emitter.Origin, emitter.Origin + SegmentEnd));
        _window!.SetStatus($"{name}: {effect.Systems.Count} systems, {effect.ParticleCount} particles, "
                            + $"{effect.Strips.Count} strips");
    }

    private async void PlayModelEffect(string name)
    {
        var world = _world!;
        var effect = await world.EffectLibrary.ReadModelEffect(name);

        if (_world != world)
        {
            return;
        }

        if (effect == null)
        {
            SetNotLoadedStatus(name);

            return;
        }

        StopPlayed();

        var manager = world.EffectRenderer.Manager;

        _playedId = _window!.SelectedDummyId is { } dummyId
            ? manager.Start(effect, FindFollowed(world), FollowMode.Bind, dummyId, loops: true)
            : manager.Start(effect, FindEmitter(world), loops: true);
        _window!.SetStatus($"{name}: {effect.SubEffects.Count} sub-effects, {effect.Length:0.00} s");
    }

    private void SetNotLoadedStatus(string name)
    {
        _window!.SetStatus($"{name} did not load, the log tells why");
    }

    private void StopPlayed()
    {
        if (_playedId != NoEffect)
        {
            _world?.EffectRenderer.Manager.Stop(_playedId);
        }

        _playedId = NoEffect;
    }

    private IFollowedObject FindFollowed(WorldScene world)
    {
        return _window!.IsOnWeapon ? world.Player!.GetHandItem(EquipmentSlot.RightHand) : world.Player!;
    }

    private static Transform3D FindEmitter(WorldScene world)
    {
        var target = new Transform3D(Basis.Identity, world.Player!.GlobalPosition);

        return world.EffectRenderer.GlobalTransform.AffineInverse() * target;
    }

    private void TurnOff()
    {
        IsOn = false;
    }
}
