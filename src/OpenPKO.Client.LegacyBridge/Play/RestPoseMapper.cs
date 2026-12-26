namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class RestPoseMapper
    {
        public const short SeatPose = 16;

        public const short WaitingPose = 1;

        public static short ToPose(bool isResting)
        {
            return isResting ? SeatPose : WaitingPose;
        }

        public static bool IsResting(short pose)
        {
            return pose == SeatPose;
        }
    }
}
