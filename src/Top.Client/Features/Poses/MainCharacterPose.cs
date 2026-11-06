using System;
using System.Numerics;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Poses;

public class MainCharacterPose(uint worldId, TimeProvider timeProvider)
{
    private const float ArrivalMargin = 1f;

    private const float HalfTurn = 180f;

    private const int FullTurn = 360;

    private static readonly TimeSpan SitInterval = TimeSpan.FromMilliseconds(500);

    private PoseState _state = PoseState.None;

    private PostureTarget? _target;

    private int _returnRestAngle;

    private long? _sitTimestamp;

    public bool IsResting => _state == PoseState.Rest;

    // TODO: ignore the key while a stall is open and while the character fights, once the client knows both states.
    public MainCharacterPoseStep ToggleRest(int angle, bool isOnBoat, bool isMoving, bool canMove)
    {
        if (isOnBoat || isMoving || !canMove)
        {
            return MainCharacterPoseStep.None;
        }

        if (_state == PoseState.Posture)
        {
            var stop = StandUp(angle);

            _state = PoseState.ReturningToRest;
            _returnRestAngle = angle;

            return stop;
        }

        if (_state == PoseState.Rest)
        {
            return StandUp(angle);
        }

        _state = PoseState.Rest;

        return Sit(angle);
    }

    public MainCharacterPoseStep TurnInRest(Vector2 position, Vector2 point)
    {
        if (_state != PoseState.Rest
            || (_sitTimestamp is { } sent && timeProvider.GetElapsedTime(sent) <= SitInterval))
        {
            return MainCharacterPoseStep.None;
        }

        var direction = point - position;
        var angle = (int)MathF.Round(MathF.Atan2(direction.X, -direction.Y) * HalfTurn / MathF.PI);

        return Sit((angle + FullTurn) % FullTurn);
    }

    public MainCharacterPoseStep TakePosture(CharacterPosture posture, float bodyRadius, bool isOnBoat,
        bool isAnchorTaken)
    {
        if (isOnBoat || isAnchorTaken || (_state == PoseState.Posture && _target?.Posture == posture))
        {
            return MainCharacterPoseStep.None;
        }

        var stop = StandUp(posture.Angle);
        var target = new PostureTarget(posture, MeasureStandOff(posture, bodyRadius), bodyRadius + ArrivalMargin);

        _state = PoseState.WalkingToPosture;
        _target = target;

        return stop with { WalkTarget = target.StandOff };
    }

    public MainCharacterPoseStep StandUp(int angle)
    {
        var state = _state;

        _state = PoseState.None;

        return state switch
        {
            PoseState.Rest => new MainCharacterPoseStep(new RestCommand(worldId, angle, isResting: false)),
            PoseState.Posture => new MainCharacterPoseStep(ReturnPoint: _target!.StandOff),
            _ => MainCharacterPoseStep.None,
        };
    }

    public MainCharacterPoseStep Update(Vector2 position, bool isMoving)
    {
        if (isMoving)
        {
            return MainCharacterPoseStep.None;
        }

        switch (_state)
        {
            case PoseState.WalkingToPosture when Vector2.Distance(position, _target!.Posture.Position) <= _target.ArrivalDistance:
                _state = PoseState.Posture;

                return new MainCharacterPoseStep(Posture: new PostureCommand(worldId, _target.Posture));
            case PoseState.WalkingToPosture:
                _state = PoseState.None;

                return MainCharacterPoseStep.None;
            case PoseState.ReturningToRest:
                _state = PoseState.Rest;

                return Sit(_returnRestAngle);
            default:
                return MainCharacterPoseStep.None;
        }
    }

    private MainCharacterPoseStep Sit(int angle)
    {
        _sitTimestamp = timeProvider.GetTimestamp();

        return new MainCharacterPoseStep(new RestCommand(worldId, angle, isResting: true));
    }

    private static Vector2 MeasureStandOff(CharacterPosture posture, float bodyRadius)
    {
        var angle = posture.Angle * MathF.PI / HalfTurn;

        return posture.Position + (new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * bodyRadius);
    }

    private record PostureTarget(CharacterPosture Posture, Vector2 StandOff, float ArrivalDistance);

    private enum PoseState
    {
        None,
        Rest,
        WalkingToPosture,
        Posture,
        ReturningToRest,
    }
}
