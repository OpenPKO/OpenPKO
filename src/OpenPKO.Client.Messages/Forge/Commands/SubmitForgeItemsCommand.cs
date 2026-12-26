using System.Collections.Generic;
using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.Messages.Forge.Commands
{
    public record SubmitForgeItemsCommand(ForgeKind Kind, IReadOnlyList<int> BagSlots) : IServerCommand;
}
