using System;
using System.Collections.Generic;
using Top.Contracts;

namespace Top.Client.Messages.Play.Data
{
    public record ChangedAttributes
    {
        public int? Level { get; init; }

        public int? Health { get; init; }

        public int? MaxHealth { get; init; }

        public int? Mana { get; init; }

        public int? MaxMana { get; init; }

        public int? Job { get; init; }

        public long? Experience { get; init; }

        public long? LevelThreshold { get; init; }

        public long? NextLevelThreshold { get; init; }

        public long? Gold { get; init; }

        public int? SkillPoints { get; init; }

        public int? LifeSkillPoints { get; init; }

        public int? StatPoints { get; init; }

        public int? Fame { get; init; }

        public int? RebirthLevel { get; init; }

        public long? RebirthExperience { get; init; }

        public float? MoveSpeed { get; init; }

        public TimeSpan? AttackTime { get; init; }

        public IReadOnlyDictionary<CharacterStat, int>? Stats { get; init; }

        public IReadOnlyDictionary<CharacterStat, int>? BaseStats { get; init; }
    }
}
