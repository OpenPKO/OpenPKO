using System.Collections.Generic;
using Top.Client.Messages.Stall.Data;

namespace Top.Client.Messages.Stall.Commands
{
    public record SetUpStallCommand(string Name, IReadOnlyList<SetUpStallItem> Items) : IServerCommand;
}
