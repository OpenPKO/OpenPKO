using Godot;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Characters;

public record MountSeat(int CharacterId, int BoneId, int RiderActionId, float RiderHeight, Vector2 Offset)
{
    private const int FirstRiderTypeId = 1;

    private const int WaitingAction = 1;

    private const int ShowAction = 2;

    private const int FightWaitingAction = 4;

    private const int RunAction = 5;

    private const int FightRunAction = 6;

    private const int SeatAction = 16;

    private const int SecondSeatAction = 30;

    public static MountSeat? Find(ItemMount mount, int riderTypeId)
    {
        var index = riderTypeId - FirstRiderTypeId;

        return index >= 0 && index < mount.RiderHeights.Length && index < mount.RiderActionIds.Length
            ? new MountSeat(mount.CharacterId, mount.BoneId, mount.RiderActionIds[index], mount.RiderHeights[index],
                new Vector2(mount.Offset.X, mount.Offset.Y))
            : null;
    }

    public static int? SelectMountAction(int riderPose)
    {
        return riderPose switch
        {
            SeatAction or SecondSeatAction or ShowAction or WaitingAction or FightWaitingAction => WaitingAction,
            RunAction or FightRunAction => RunAction,
            _ => null,
        };
    }

    public float MeasureRideHeight(float boneHeight)
    {
        return boneHeight + RiderHeight;
    }

    public Vector3 MeasureMountPosition(Vector3 riderPelvis, float rideHeight)
    {
        return new Vector3(riderPelvis.X - Offset.X, -rideHeight, riderPelvis.Z - Offset.Y);
    }
}
