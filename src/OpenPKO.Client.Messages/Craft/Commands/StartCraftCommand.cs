using System.Collections.Generic;
using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Commands
{
    public record StartCraftCommand(CraftSkill Skill, uint NpcId, IReadOnlyList<int?> BagSlots) : IServerCommand;
}
