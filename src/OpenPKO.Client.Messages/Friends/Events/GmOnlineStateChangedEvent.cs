namespace OpenPKO.Client.Messages.Friends.Events
{
    public class GmOnlineStateChangedEvent : IServerEvent
    {
        public GmOnlineStateChangedEvent(uint characterId, bool isOnline)
        {
            CharacterId = characterId;
            IsOnline = isOnline;
        }

        public uint CharacterId { get; }

        public bool IsOnline { get; }
    }
}
