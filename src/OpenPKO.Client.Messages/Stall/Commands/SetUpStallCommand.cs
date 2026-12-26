using System.Collections.Generic;
using OpenPKO.Client.Messages.Stall.Data;

namespace OpenPKO.Client.Messages.Stall.Commands
{
    public record SetUpStallCommand(string Name, IReadOnlyList<SetUpStallItem> Items) : IServerCommand;
}
