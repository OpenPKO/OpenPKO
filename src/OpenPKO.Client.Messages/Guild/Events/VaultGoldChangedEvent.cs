namespace OpenPKO.Client.Messages.Guild.Events
{
    public record VaultGoldChangedEvent(long Gold) : IServerEvent;
}
