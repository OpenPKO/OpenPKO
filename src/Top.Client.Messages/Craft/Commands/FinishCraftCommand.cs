using System.Collections.Generic;
using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Commands
{
    public record FinishCraftCommand(CraftSkill Skill, uint NpcId, IReadOnlyList<int?> BagSlots, int? Answer)
        : IServerCommand;
}
