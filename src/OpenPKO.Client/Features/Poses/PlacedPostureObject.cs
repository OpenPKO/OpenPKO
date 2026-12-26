using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Poses;

public record PlacedPostureObject(PostureEntry Entry, MapPlacement Placement, Transform3D Transform, Aabb Bounds)
{
    private const int SitAction = 30;

    private const int LeanAction = 31;

    private const int FacingTurn = 90;

    private const float HalfTurn = 180f;

    private const float FullTurn = 360f;

    public CharacterPosture ToPosture()
    {
        var anchor = Transform * MapSpace.ToWorld(Entry.Anchor.X, Entry.Anchor.Y, Entry.Anchor.Z);
        var helperAngle = Entry.Yaw + Placement.Yaw - HalfTurn;
        var arcTangentAngle = HalfTurn - Mathf.PosMod(HalfTurn - helperAngle, FullTurn);

        return new CharacterPosture(Entry.Posture == PostureKind.Sit ? SitAction : LeanAction,
            (int)arcTangentAngle + FacingTurn, new System.Numerics.Vector2(anchor.X, anchor.Z), anchor.Y);
    }
}
