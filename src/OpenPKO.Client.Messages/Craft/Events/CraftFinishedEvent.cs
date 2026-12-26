using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Events
{
    public record CraftFinishedEvent(CraftSkill Skill, int? ProductBagSlot, string Text) : IServerEvent;
}
