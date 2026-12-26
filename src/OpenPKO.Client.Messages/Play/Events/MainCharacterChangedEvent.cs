namespace OpenPKO.Client.Messages.Play.Events
{
    public class MainCharacterChangedEvent : IServerEvent
    {
        public MainCharacterChangedEvent(uint worldId, uint mainCharacterId)
        {
            WorldId = worldId;
            MainCharacterId = mainCharacterId;
        }

        public uint WorldId { get; }

        public uint MainCharacterId { get; }
    }
}
