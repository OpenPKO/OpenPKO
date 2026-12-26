using System.Collections.Generic;
using Top.Client.Messages.Forge.Data;

namespace Top.Client.Messages.Forge.Commands
{
    public record SubmitForgeItemsCommand(ForgeKind Kind, IReadOnlyList<int> BagSlots) : IServerCommand;
}
