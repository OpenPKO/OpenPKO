using System;
using System.Collections.Generic;
using Top.Client.Messages.Play.Data;
using Top.Contracts;
using Top.Legacy.Protocol.Messages.Characters;

namespace Top.Client.LegacyBridge.Play
{
    public static class ChangedAttributesMapper
    {
        private static readonly int StatCount = Enum.GetValues<CharacterStat>().Length;

        public static ChangedAttributes ToChangedAttributes(IReadOnlyList<CharacterAttribute> attributes)
        {
            if (attributes == null)
            {
                throw new ArgumentNullException(nameof(attributes));
            }

            var changed = new ChangedAttributes();
            Dictionary<CharacterStat, int>? stats = null;
            Dictionary<CharacterStat, int>? baseStats = null;

            foreach (var attribute in attributes)
            {
                if (ToStat(attribute.Id, CharacterAttribute.Strength) is { } stat)
                {
                    (stats ??= [])[stat] = (int)attribute.Value;
                }
                else if (ToStat(attribute.Id, CharacterAttribute.BaseStrength) is { } baseStat)
                {
                    (baseStats ??= [])[baseStat] = (int)attribute.Value;
                }

                changed = attribute.Id switch
                {
                    CharacterAttribute.Level => changed with { Level = (int)attribute.Value },
                    CharacterAttribute.Health => changed with { Health = (int)attribute.Value },
                    CharacterAttribute.MaxHealth => changed with { MaxHealth = (int)attribute.Value },
                    CharacterAttribute.Mana => changed with { Mana = (int)attribute.Value },
                    CharacterAttribute.MaxMana => changed with { MaxMana = (int)attribute.Value },
                    CharacterAttribute.Job => changed with { Job = (int)attribute.Value },
                    CharacterAttribute.Fame => changed with { Fame = (int)attribute.Value },
                    CharacterAttribute.StatPoints => changed with { StatPoints = (int)attribute.Value },
                    CharacterAttribute.RebirthLevel => changed with { RebirthLevel = (int)attribute.Value },
                    CharacterAttribute.RebirthExperience => changed with { RebirthExperience = attribute.Value },
                    CharacterAttribute.Experience => changed with { Experience = attribute.Value },
                    CharacterAttribute.LevelThreshold => changed with { LevelThreshold = attribute.Value },
                    CharacterAttribute.NextLevelThreshold => changed with { NextLevelThreshold = attribute.Value },
                    CharacterAttribute.Gold => changed with { Gold = attribute.Value },
                    CharacterAttribute.SkillPoints => changed with { SkillPoints = (int)attribute.Value },
                    CharacterAttribute.LifeSkillPoints => changed with { LifeSkillPoints = (int)attribute.Value },
                    CharacterAttribute.MoveSpeed => changed with
                    {
                        MoveSpeed = MoveSpeedMapper.ToMoveSpeed((int)attribute.Value)
                    },
                    CharacterAttribute.AttackSpeed => changed with
                    {
                        AttackTime = TimeSpan.FromMilliseconds(attribute.Value)
                    },
                    // TODO: report the other attributes of the block when the client shows them.
                    _ => changed,
                };
            }

            return changed with { Stats = stats, BaseStats = baseStats };
        }

        private static CharacterStat? ToStat(byte attributeId, byte firstId)
        {
            var index = attributeId - firstId;

            return index >= 0 && index < StatCount ? (CharacterStat)index : null;
        }
    }
}
