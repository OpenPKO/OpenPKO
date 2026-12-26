namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLogEntry
    {
        public MissionLogEntry(ushort id, byte state)
        {
            Id = id;
            State = state;
        }

        public ushort Id { get; }

        public byte State { get; }
    }
}
