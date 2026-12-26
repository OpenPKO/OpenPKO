using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class SkillBagChangedEvent : IServerEvent
    {
        public SkillBagChangedEvent(uint worldId, SkillBagSyncType syncType, int defaultSkillId,
            IReadOnlyList<BagSkill> skills)
        {
            WorldId = worldId;
            SyncType = syncType;
            DefaultSkillId = defaultSkillId;
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
        }

        public uint WorldId { get; }

        public SkillBagSyncType SyncType { get; }

        public int DefaultSkillId { get; }

        public IReadOnlyList<BagSkill> Skills { get; }
    }
}
