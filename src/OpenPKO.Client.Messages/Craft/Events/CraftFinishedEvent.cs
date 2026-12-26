using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Events
{
    public record CraftFinishedEvent(CraftSkill Skill, int? ProductBagSlot, string Text) : IServerEvent;
}
