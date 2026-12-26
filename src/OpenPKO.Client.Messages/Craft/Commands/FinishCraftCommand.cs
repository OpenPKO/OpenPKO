using System.Collections.Generic;
using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Commands
{
    public record FinishCraftCommand(CraftSkill Skill, uint NpcId, IReadOnlyList<int?> BagSlots, int? Answer)
        : IServerCommand;
}
