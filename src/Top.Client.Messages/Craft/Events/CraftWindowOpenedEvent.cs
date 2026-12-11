using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Events
{
    public record CraftWindowOpenedEvent(CraftSkill Skill) : IServerEvent;
}
