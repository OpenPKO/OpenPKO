using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Events
{
    public record CraftRunRejectedEvent(CraftSkill Skill) : IServerEvent;
}
