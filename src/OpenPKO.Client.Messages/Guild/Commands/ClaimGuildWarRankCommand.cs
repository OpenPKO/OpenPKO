namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ClaimGuildWarRankCommand(int Rank, int Bid) : IServerCommand;
}
