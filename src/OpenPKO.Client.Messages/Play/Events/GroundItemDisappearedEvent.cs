namespace OpenPKO.Client.Messages.Play.Events
{
    public class GroundItemDisappearedEvent : IServerEvent
    {
        public GroundItemDisappearedEvent(uint worldId)
        {
            WorldId = worldId;
        }

        public uint WorldId { get; }
    }
}
