using System;
using Top.Client.Messages.Craft.Data;

namespace Top.Client.Messages.Craft.Events
{
    public record CraftRunStartedEvent(CraftSkill Skill, TimeSpan RunTime, string Text) : IServerEvent;
}
