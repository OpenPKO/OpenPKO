namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record RejectGuildApplicantCommand(uint CharacterId) : IServerCommand;
}
