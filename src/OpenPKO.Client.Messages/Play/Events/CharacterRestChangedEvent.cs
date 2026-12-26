namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterRestChangedEvent : IServerEvent
    {
        public CharacterRestChangedEvent(uint worldId, int angle, bool isResting)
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
