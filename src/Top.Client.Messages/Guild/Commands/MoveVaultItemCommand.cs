using Top.Client.Messages.Storage.Data;

namespace Top.Client.Messages.Guild.Commands
{
    public record MoveVaultItemCommand(StorageMove Move) : IServerCommand;
}
