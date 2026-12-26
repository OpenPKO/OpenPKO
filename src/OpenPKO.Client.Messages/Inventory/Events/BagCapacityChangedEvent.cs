namespace OpenPKO.Client.Messages.Inventory.Events
{
    public class BagCapacityChangedEvent : IServerEvent
    {
        public BagCapacityChangedEvent(uint worldId, int capacity)
        {
            WorldId = worldId;
            Capacity = capacity;
        }

        public uint WorldId { get; }

        public int Capacity { get; }
    }
}
