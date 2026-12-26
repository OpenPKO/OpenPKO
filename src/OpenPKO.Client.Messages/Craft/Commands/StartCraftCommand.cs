using System.Collections.Generic;
using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Commands
{
    public record StartCraftCommand(CraftSkill Skill, uint NpcId, IReadOnlyList<int?> BagSlots) : IServerCommand;
}
