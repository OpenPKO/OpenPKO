namespace OpenPKO.Client.Messages.Guild.Data
{
    public record GuildWarRank(int Rank, bool IsHeld, bool IsClosed, string HolderGuildName,
        string ChallengerGuildName, int Bid)
    {
        public static GuildWarRank Empty(int rank)
        {
            return new GuildWarRank(rank, false, false, string.Empty, string.Empty, 0);
        }
    }
}
