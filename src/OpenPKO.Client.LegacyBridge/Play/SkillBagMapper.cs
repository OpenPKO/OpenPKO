using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class SkillBagMapper
    {
        private const float MillisecondsPerSecond = 1000f;

        public static SkillBagChangedEvent ToSkillBagChangedEvent(uint worldId, byte syncType, short defaultSkillId,
            IReadOnlyList<SkillSlot> skills)
        {
            if (skills == null)
            {
                throw new ArgumentNullException(nameof(skills));
            }

            return new SkillBagChangedEvent(worldId, (SkillBagSyncType)syncType, defaultSkillId,
                skills.Select(ToBagSkill).ToArray());
        }

        private static BagSkill ToBagSkill(SkillSlot slot)
        {
            return new BagSkill(slot.Id, slot.State != 0, slot.Level, slot.UseSp, slot.UseEndure, slot.UseEnergy,
                slot.ResumeTime / MillisecondsPerSecond, ToSkillArea(slot.Range));
        }

        private static CastArea ToSkillArea(IReadOnlyList<short> range)
        {
            var shape = (AreaShape)range[0];

            return shape switch
            {
                AreaShape.Line => new CastArea(shape)
                {
                    Length = MapPointMapper.ToMeters(range[1]), Width = MapPointMapper.ToMeters(range[2])
                },
                AreaShape.Fan => new CastArea(shape)
                {
                    Radius = MapPointMapper.ToMeters(range[1]), Angle = range[2]
                },
                AreaShape.Square => new CastArea(shape) { HalfSide = MapPointMapper.ToMeters(range[1]) },
                AreaShape.Circle => new CastArea(shape) { Radius = MapPointMapper.ToMeters(range[1]) },
                _ => CastArea.None,
            };
        }
    }
}
