namespace OpenPKO.Client.Messages.Friends.Events
{
    public class GmLoggedOutEvent : IServerEvent
    {
        public GmLoggedOutEvent(uint characterId)
        {
            CharacterId = characterId;
        }

        public uint CharacterId { get; }
    }
}
