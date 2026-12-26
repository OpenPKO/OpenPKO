using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class SkillStatesChangedEvent : IServerEvent
    {
        public SkillStatesChangedEvent(uint worldId, IReadOnlyList<CharacterSkillState> states)
        {
            WorldId = worldId;
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public uint WorldId { get; }

        public IReadOnlyList<CharacterSkillState> States { get; }
    }
}
