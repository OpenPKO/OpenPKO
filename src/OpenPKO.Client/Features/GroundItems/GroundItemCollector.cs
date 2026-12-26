using Godot;
using OpenPKO.Client.Features.Characters.Movement;

namespace OpenPKO.Client.Features.GroundItems;

public partial class GroundItemCollector : Node
{
    private const float PickUpRange = 7f;

    private const float MovingPickUpRange = 8f;

    private uint? _targetWorldId;

    [Export] public GroundItemSpawner Spawner { get; set; } = null!;

    [Export] public Timer AutoPickTimer { get; set; } = null!;

    [Signal]
    public delegate void WalkRequestedEventHandler(Vector2 groundPoint);

    [Signal]
    public delegate void PickUpRequestedEventHandler(uint worldId, int handle);

    public bool IsAutoPickOn
    {
        get => !AutoPickTimer.IsStopped();
        set
        {
            if (value)
            {
                AutoPickTimer.Start();
            }
            else
            {
                AutoPickTimer.Stop();
            }
        }
    }

    public void Collect(uint worldId, PredictedMotion motion)
    {
        Cancel();

        if (Spawner.Find(worldId) is not { IsPickable: true } item)
        {
            return;
        }

        if (!motion.IsMoving && IsInRange(item, motion, PickUpRange))
        {
            PickUp(item);

            return;
        }

        _targetWorldId = worldId;
        EmitSignal(SignalName.WalkRequested, item.MapPosition);
    }

    public void CollectAll(PredictedMotion motion)
    {
        foreach (var item in Spawner.FindPickable(motion.Character.Motion.MapPosition,
                     motion.IsMoving ? MovingPickUpRange : PickUpRange))
        {
            PickUp(item);
        }
    }

    public void Cancel()
    {
        _targetWorldId = null;
    }

    public void Update(PredictedMotion motion)
    {
        if (_targetWorldId is not { } worldId)
        {
            return;
        }

        if (Spawner.Find(worldId) is not { IsPickable: true } item)
        {
            Cancel();

            return;
        }

        if (motion.IsMoving)
        {
            return;
        }

        Cancel();

        if (IsInRange(item, motion, PickUpRange))
        {
            PickUp(item);
        }
    }

    private static bool IsInRange(GroundItem item, PredictedMotion motion, float range)
    {
        return item.MapPosition.DistanceTo(motion.Character.Motion.MapPosition) <= range;
    }

    private void PickUp(GroundItem item)
    {
        EmitSignal(SignalName.PickUpRequested, item.WorldId, item.Handle);
    }
}
