namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogEntry
    {
        public const short GoldWithdrawal = 0;

        public const short GoldDeposit = 1;

        public const short ItemWithdrawal = 2;

        public const short ItemDeposit = 3;

        public GuildBankLogEntry(short type, long time, long value, short count, short characterId)
        {
            Type = type;
            Time = time;
            Value = value;
            Count = count;
            CharacterId = characterId;
        }

        public short Type { get; }

        public long Time { get; }

        public long Value { get; }

        public short Count { get; }

        public short CharacterId { get; }
    }
}
