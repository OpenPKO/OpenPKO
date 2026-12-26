using OpenPKO.Client.Messages.Storage.Data;

namespace OpenPKO.Client.Messages.Guild.Commands
{
    public record MoveVaultItemCommand(StorageMove Move) : IServerCommand;
}
