namespace OpenPKO.Client.Messages.Play.Commands
{
    public class RestCommand : IServerCommand
    {
        public RestCommand(uint worldId, int angle, bool isResting)
        {
            WorldId = worldId;
            Angle = angle;
            IsResting = isResting;
        }

        public uint WorldId { get; }

        public int Angle { get; }

        public bool IsResting { get; }
    }
}
