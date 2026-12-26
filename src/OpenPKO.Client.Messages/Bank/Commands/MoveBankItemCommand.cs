using OpenPKO.Client.Messages.Storage.Data;

namespace OpenPKO.Client.Messages.Bank.Commands
{
    public record MoveBankItemCommand(uint WorldId, StorageMove Move) : IServerCommand;
}
