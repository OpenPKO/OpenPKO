namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record ApproveGuildApplicantCommand(uint CharacterId) : IServerCommand;
}
