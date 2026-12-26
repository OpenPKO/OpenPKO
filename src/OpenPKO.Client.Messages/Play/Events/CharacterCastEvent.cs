using System;
using System.Collections.Generic;
using System.Numerics;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterCastEvent : IServerEvent
    {
        public CharacterCastEvent(uint worldId, int fightId, int skillId, TimeSpan skillTime, uint? targetId,
            Vector2? targetPosition, FightStates fightState, ChangedAttributes attributes,
            IReadOnlyList<CharacterSkillState> skillStates)
        {
            WorldId = worldId;
            FightId = fightId;
            SkillId = skillId;
            SkillTime = skillTime;
            TargetId = targetId;
            TargetPosition = targetPosition;
            FightState = fightState;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            SkillStates = skillStates ?? throw new ArgumentNullException(nameof(skillStates));
        }

        public uint WorldId { get; }

        public int FightId { get; }

        public int SkillId { get; }

        public TimeSpan SkillTime { get; }

        public uint? TargetId { get; }

        public Vector2? TargetPosition { get; }

        public FightStates FightState { get; }

        public ChangedAttributes Attributes { get; }

        public IReadOnlyList<CharacterSkillState> SkillStates { get; }
    }
}
