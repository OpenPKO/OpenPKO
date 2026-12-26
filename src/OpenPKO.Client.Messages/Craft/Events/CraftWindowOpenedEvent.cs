using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Events
{
    public record CraftWindowOpenedEvent(CraftSkill Skill) : IServerEvent;
}
