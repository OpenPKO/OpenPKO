namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ChallengeGuildWarRankCommand(int Rank, int Bid) : IServerCommand;
}
