using Godot;

namespace OpenPKO.Client.Features.Characters.Movement;

public partial class FollowRing : GroundRing
{
    private Character? _target;

    [Export] public float WalkDiameter { get; set; } = 1f;

    [Export] public float ShipDiameter { get; set; } = 8.5f;

    public void ChangeTarget(Character? target)
    {
        if (target != null && target != _target)
        {
            Color = ThemeDB.GetProjectTheme().GetColor(FollowRingStyle.EdgeName, FollowRingStyle.Type);
        }

        _target = target;

        PlaceUnderTarget();
    }

    public override void _Process(double delta)
    {
        PlaceUnderTarget();
    }

    private void PlaceUnderTarget()
    {
        Visible = _target != null && IsInstanceValid(_target) && _target.IsInsideTree();

        if (Visible)
        {
            PlaceUnder(_target!, _target!.IsShip ? ShipDiameter : WalkDiameter);
        }
    }
}
