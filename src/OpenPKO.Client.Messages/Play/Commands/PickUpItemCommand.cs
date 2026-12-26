namespace OpenPKO.Client.Messages.Play.Commands
{
    public class PickUpItemCommand : IServerCommand
    {
        public PickUpItemCommand(uint worldId, uint itemWorldId, int itemHandle)
        {
            WorldId = worldId;
            ItemWorldId = itemWorldId;
            ItemHandle = itemHandle;
        }

        public uint WorldId { get; }

        public uint ItemWorldId { get; }

        public int ItemHandle { get; }
    }
}
