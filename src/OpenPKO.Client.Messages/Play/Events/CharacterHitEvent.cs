using System;
using System.Numerics;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class CharacterHitEvent : IServerEvent
    {
        public CharacterHitEvent(uint worldId, uint sourceId, int skillId, HitResult target, HitResult? source,
            bool isCritical, bool isMissed, Vector2? knockBackPosition)
        {
            WorldId = worldId;
            SourceId = sourceId;
            SkillId = skillId;
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Source = source;
            IsCritical = isCritical;
            IsMissed = isMissed;
            KnockBackPosition = knockBackPosition;
        }

        public uint WorldId { get; }

        public uint SourceId { get; }

        public int SkillId { get; }

        public HitResult Target { get; }

        public HitResult? Source { get; }

        public bool IsCritical { get; }

        public bool IsMissed { get; }

        public Vector2? KnockBackPosition { get; }

        public int FightId { get; init; }

        public Vector2 SourcePosition { get; init; }
    }
}
