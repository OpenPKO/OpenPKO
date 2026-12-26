using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Events
{
    public record CraftRunRejectedEvent(CraftSkill Skill) : IServerEvent;
}
