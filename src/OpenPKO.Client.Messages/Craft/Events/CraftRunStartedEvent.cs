using System;
using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Messages.Craft.Events
{
    public record CraftRunStartedEvent(CraftSkill Skill, TimeSpan RunTime, string Text) : IServerEvent;
}
