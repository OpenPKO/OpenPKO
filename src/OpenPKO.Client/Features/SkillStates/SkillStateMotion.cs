using System.Linq;
using System.Threading;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.SkillStates;

public partial class SkillStateMotion : Node
{
    private const double LegacyFrameSeconds = 1.0 / 30.0;

    private const string SwayModelPath = "models/item/rot.glb";

    private const float TornadoRadius = 2f;

    private const float TornadoAngleStep = 13f;

    private const float TornadoRiseStep = 0.25f;

    private const float TornadoHighestRiseStart = 5f;

    private Character _character = null!;

    private ModelFactory _modelFactory = null!;

    private bool _isTornado;

    private Vector2 _tornadoMapCentre;

    private Vector2 _tornadoPoint;

    private float _tornadoAngle;

    private float _tornadoHeight;

    private Vector3 _tornadoCentre;

    private double _tornadoTime;

    private bool _isDizzy;

    private bool _isSwayRequested;

    private Animation? _sway;

    private int _swayTrack;

    private double _swayTime;

    public static SkillStateMotion Create(Character character, ModelFactory modelFactory)
    {
        var motion = new SkillStateMotion
        {
            Name = nameof(SkillStateMotion), _character = character, _modelFactory = modelFactory,
        };

        character.SkillStates.Changed += motion.FollowStates;
        motion.SetProcess(false);

        return motion;
    }

    public override void _Process(double delta)
    {
        if (!_isTornado && !_isDizzy)
        {
            SetProcess(false);

            return;
        }

        if (_isTornado)
        {
            StepTornado(delta);
        }

        if (_isDizzy && _sway is { } sway)
        {
            _swayTime = (_swayTime + delta) % sway.Length;
            _character.TiltBody(sway.RotationTrackInterpolate(_swayTrack, _swayTime));
        }
    }

    private static bool IsTornado(SkillState state)
    {
        return state.Entry.ActionIds.Contains((int)Transition.Tornado);
    }

    private static int FindRotationTrack(Animation animation)
    {
        return Enumerable.Range(0, animation.GetTrackCount())
            .FirstOrDefault(index => animation.TrackGetType(index) == Animation.TrackType.Rotation3D, -1);
    }

    private void StepTornado(double delta)
    {
        _tornadoTime += delta;

        while (_tornadoTime >= LegacyFrameSeconds)
        {
            _tornadoTime -= LegacyFrameSeconds;
            TurnTornado();
        }

        PlaceOnTornado();
    }

    private void TurnTornado()
    {
        _tornadoAngle += TornadoAngleStep;

        var radians = Mathf.DegToRad(_tornadoAngle);

        _tornadoPoint = _tornadoMapCentre + (new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians)) * TornadoRadius);

        if (_tornadoHeight <= TornadoHighestRiseStart)
        {
            _tornadoHeight += TornadoRiseStep;
        }
    }

    private void FollowStates(SkillStateChange change)
    {
        if (!_character.Entry.Movement.Liftable)
        {
            return;
        }

        var states = _character.SkillStates.States;
        var isDizzy = states.Any(state => state.Entry.MakesDizzy);

        if (isDizzy && !_isDizzy)
        {
            StopActions();
        }

        FollowTornado(states.Any(IsTornado));
        FollowSway(isDizzy);
    }

    private void StopActions()
    {
        if (_character.State.ControlType != CharacterControlType.Player || _character.State.IsResting)
        {
            return;
        }

        _character.Motion.Stop();
        _character.Attack.End();
    }

    private void FollowTornado(bool isOn)
    {
        if (isOn == _isTornado)
        {
            return;
        }

        _isTornado = isOn;

        var motion = _character.Motion;

        if (isOn)
        {
            _tornadoMapCentre = motion.MapPosition;
            _tornadoPoint = _tornadoMapCentre;
            _tornadoAngle = motion.Yaw;
            _tornadoHeight = 0f;
            _tornadoCentre = _character.Position;
            _tornadoTime = 0.0;
            SetProcess(true);

            return;
        }

        _character.HeightOffset = 0f;
        _character.CameraTarget.Position = Vector3.Zero;
        motion.SnapTo(_tornadoMapCentre);
    }

    private void FollowSway(bool isOn)
    {
        if (isOn == _isDizzy)
        {
            return;
        }

        _isDizzy = isOn;

        if (!isOn)
        {
            _character.TiltBody(Quaternion.Identity);

            return;
        }

        _swayTime = 0.0;
        SetProcess(true);

        if (!_isSwayRequested)
        {
            _isSwayRequested = true;
            LoadSway();
        }
    }

    private async void LoadSway()
    {
        await _modelFactory.Import(SwayModelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInstanceValid(this))
        {
            return;
        }

        if (_modelFactory.Instantiate(SwayModelPath) is not { } model)
        {
            Log.Warning($"the dizzy sway model {SwayModelPath} did not load");

            return;
        }

        var player = model.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName);
        var sway = player?.GetAnimationList() is [var name, ..] ? player.GetAnimation(name) : null;

        model.Free();

        var track = sway == null ? -1 : FindRotationTrack(sway);

        if (track < 0)
        {
            Log.Warning($"the dizzy sway model {SwayModelPath} has no rotation track");

            return;
        }

        _sway = sway;
        _swayTrack = track;
    }

    private void PlaceOnTornado()
    {
        _character.HeightOffset = _tornadoHeight;
        _character.Motion.SnapTo(_tornadoPoint);
        _character.CameraTarget.Position = _character.Transform.AffineInverse() * _tornadoCentre;
    }
}
