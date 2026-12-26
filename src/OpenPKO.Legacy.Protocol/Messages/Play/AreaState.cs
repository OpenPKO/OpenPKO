namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class AreaState
    {
        public const byte PlaceholderId = 0;

        public AreaState(byte id, byte level, uint sourceWorldId, byte fightId)
        {
            Id = id;
            Level = level;
            SourceWorldId = sourceWorldId;
            FightId = fightId;
        }

        public byte Id { get; }

        public byte Level { get; }

        public uint SourceWorldId { get; }

        public byte FightId { get; }

        public bool IsPlaceholder => Id == PlaceholderId;
    }
}
