using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Logging;
using Original = OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps characterinfo rows to character entries, naming the model each one
    /// converts to and the rig entry it animates through, which is its action
    /// set. A player wears its default parts; a monster is one merged model
    /// named after its skeleton. A ship or a tower is built of a part per slot.
    /// A row on a model cut with the action set of another row takes the rig of
    /// that action set, and is reported.
    /// </summary>
    public class CharacterTableUnit(ClientTables tables, SoundFileLookup sounds) : ITableUnit
    {
        private const float CentimetresPerMetre = 100f;

        private const float PercentPerFraction = 100f;

        private const float AttackSpeedPerInterval = 100000f;

        private const float KnockbackChance = 1f / 9f;

        private const int KnockbackDieAction = 1;

        private const int EndOfList = -1;

        private static readonly float[] LowHpThresholds = [0.2f, 0.5f, 0.8f];

        /// <summary>
        /// The original hides the attached effects of these types (CHA1 to CHA4), and shows only the running effects.
        /// </summary>
        private static readonly int[] HiddenAttachedEffectTypes = [45, 48, 49, 31];

        private static readonly Dictionary<int, PlayableCharacter> PlayableCharacters = new()
        {
            [1] = new PlayableCharacter("Lance", new PortraitCamera { Angle = 30, Distance = 2.25f, Height = 0.65f }),
            [2] = new PlayableCharacter("Carsise", new PortraitCamera { Angle = 30, Distance = 2.7f, Height = 0.55f }),
            [3] = new PlayableCharacter("Phyllis", new PortraitCamera { Angle = 30, Distance = 2.25f, Height = 0.45f }),
            [4] = new PlayableCharacter("Ami", new PortraitCamera { Angle = 30, Distance = 2.1f, Height = 0.65f }),
        };

        public string Name => "characters";

        public string Path => CharacterTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Characters?.Select(Entry);
        }

        private CharacterEntry Entry(Original.CharacterInfoRecord row)
        {
            var body = CreateBody(row);
            var playable = PlayableCharacters.GetValueOrDefault(row.Id);

            return new CharacterEntry
            {
                Id = row.Id,
                Name = playable?.Name ?? row.Name,
                ControlType = (ControlType)row.ControlType,
                Body = body,
                Size = new CharacterSize { Height = row.Height, Radius = row.Radius / CentimetresPerMetre },
                Movement = new CharacterMovement
                {
                    Terrain = (MovementTerrain)row.Territory,
                    SeaLevelOffset = row.SeaHeight / CentimetresPerMetre,
                    Rotatable = row.CanFace,
                    Liftable = row.Cyclone,
                },
                Portrait = playable?.Portrait ?? FindPortrait(row.Id),
                Sounds = new CharacterSounds
                {
                    FootstepPath = FindSoundPath(row, row.FootfallSound, "footstep"),
                    BreathPath = FindSoundPath(row, row.BreathSound, "breath"),
                    DeathPath = FindSoundPath(row, row.DeathSound, "death"),
                },
                Effects = new CharacterEffects
                {
                    AttachedEffectIds = CreateAttachedEffectIds(row),
                    AnimationEventEffects = CreateAnimationEventEffects(row, body.RigId),
                    LowHp = CreateLowHpEffects(row.HpEffects ?? []),
                    SpawnEffectId = row.BornEffect,
                    DeathEffectId = row.DieEffect,
                },
                Transitions = new CharacterTransitions
                {
                    Spawn = ToTransitions(row.BirthBehaviors), Death = ToTransitions(row.DeathBehaviors),
                },
                RestActionId = row.DormancyAction,
                DeathKnockbackChance = row.DieAction == KnockbackDieAction ? KnockbackChance : 0f,
                Level = row.Level,
                Experience = row.Exp,
                Stats = CreateStats(row),
                OffHandEfficiency = row.LeftHandValue / PercentPerFraction,
                CannonballSpeed = row.Spri,
                Ai = new CharacterAi
                {
                    Type = ConvertAi(row),
                    VisionRange = row.Vision / CentimetresPerMetre,
                    ChaseRange = row.ChaseDistance / CentimetresPerMetre,
                },
                Skills = ReadChances(row.SkillIds, row.SkillRates)
                    .Select(skill => new AiSkill { SkillId = skill.Id, Chance = skill.Rate / PercentPerFraction })
                    .ToArray(),
                Loot = CreateLoot(row.DropIds, row.DropRates),
                QuestLoot = CreateLoot(row.QuestDropIds, row.QuestDropRates),
                StartingStats = playable != null ? CreateStartingStats(row) : null,
            };
        }

        private string FindSoundPath(Original.CharacterInfoRecord row, int soundId, string sound)
        {
            return sounds.Find(soundId, $"characterinfo {row.Id} '{row.Name}'", $"the character has no {sound} sound");
        }

        private Body CreateBody(Original.CharacterInfoRecord row)
        {
            var rigId = SelectRigId(row);
            Body body = row.ModalType switch
            {
                Original.CharacterModalType.MainCharacter => new PlayerBody
                {
                    Kind = CharacterKind.Player, DefaultItemIds = ClientTables.SelectDefaultItemIds(row),
                },
                Original.CharacterModalType.Boat => new ShipBody
                {
                    Kind = CharacterKind.Ship, PartPaths = SelectPartPaths<ShipSlot>(row),
                },
                Original.CharacterModalType.Employee => new TowerBody
                {
                    Kind = CharacterKind.Tower, PartPaths = SelectPartPaths<TowerSlot>(row),
                },
                _ => new CreatureBody
                {
                    Kind = CharacterKind.Creature,
                    ModelPath = OutputPaths.ModelContentPath(ContentKind.Character, $"{row.Model:D4}"),
                },
            };

            body.RigId = rigId;
            body.Scale = new Float3(row.Scaling.X, row.Scaling.Y, row.Scaling.Z);
            body.Opacity = row.Transparency / PercentPerFraction;
            body.CastsShadow = row.Shadow != 0;

            return body;
        }

        private int SelectRigId(Original.CharacterInfoRecord row)
        {
            var rigId = tables.SelectRigId(row);

            if (rigId != row.ActionId)
            {
                Log.Warning($"characterinfo {row.Id} '{row.Name}' plays action set {row.ActionId}, " +
                            $"but model {row.Model} is cut with action set {rigId}, so it takes rig {rigId}");
            }

            return rigId;
        }

        private Dictionary<TSlot, string> SelectPartPaths<TSlot>(Original.CharacterInfoRecord row)
            where TSlot : struct, Enum
        {
            var modules = tables.SelectMachineModules(row);

            return Enumerable.Range(0, modules.Length)
                .Where(slot => modules[slot] != null)
                .ToDictionary(slot => (TSlot)Enum.ToObject(typeof(TSlot), slot),
                    slot => OutputPaths.ModelContentPath(ContentKind.Machine, modules[slot]));
        }

        private PortraitCamera FindPortrait(int characterType)
        {
            return tables.ClientAttributes?.Attributes.TryGetValue(characterType, out var attribute) == true
                ? new PortraitCamera
                {
                    Angle = attribute.PortraitAngle,
                    Distance = attribute.PortraitDistance,
                    Height = attribute.PortraitHeight,
                }
                : null;
        }

        private static int[] CreateAttachedEffectIds(Original.CharacterInfoRecord row)
        {
            var effectIds = (row.FeffIds ?? []).Where(effectId => effectId != 0).ToArray();

            if (!HiddenAttachedEffectTypes.Contains(row.Id))
            {
                return effectIds;
            }

            var hidden = effectIds.Where(effectId => !EffectTableUnit.RunningEffectIds.Contains(effectId)).ToArray();

            if (hidden.Length > 0)
            {
                Log.Warning($"characterinfo {row.Id} '{row.Name}' never shows attached effects "
                            + $"{string.Join(", ", hidden)} in the original, so they are left out");
            }

            return effectIds.Except(hidden).ToArray();
        }

        private AnimationEventEffect[] CreateAnimationEventEffects(Original.CharacterInfoRecord row, int rigId)
        {
            if (row.EffectActionIds is not [var keyFrame, > 0 and var effectId, ..] ids)
            {
                return [];
            }

            var effect = new AnimationEventEffect { EffectId = effectId, Dummy = ids.Length > 2 ? ids[2] : 0 };

            effect.Event = FindEventAt(row, rigId, keyFrame);

            if (effect.Event == null)
            {
                Log.Warning($"characterinfo {row.Id} '{row.Name}' shows effect {effectId} at key frame {keyFrame}, " +
                            $"which is no one animation event of rig {rigId}, so the effect is left out");

                return [];
            }

            return [effect];
        }

        private string FindEventAt(Original.CharacterInfoRecord row, int rigId, int keyFrame)
        {
            var poses = tables.ActionsFor(rigId) ?? [];
            var clipSet = row.ModalType == Original.CharacterModalType.MainCharacter
                ? RigClipSet.Decode($"{row.Model:D4}", poses)
                : RigClipSet.DecodeWithoutStances(rigId, poses);
            var events = clipSet.Actions.Select(action => action.Events ?? []).ToList();
            var names = events.Where(actionEvents => actionEvents.Length > keyFrame)
                .Select(actionEvents => actionEvents[keyFrame].Name)
                .Distinct()
                .ToList();

            return names is [var name]
                   && events.All(actionEvents => actionEvents.Count(animationEvent => animationEvent.Name == name)
                                                 == (actionEvents.Length > keyFrame ? 1 : 0))
                ? name
                : null;
        }

        private static LowHpEffect[] CreateLowHpEffects(int[] effectIds)
        {
            return LowHpThresholds
                .Zip(effectIds, (below, effectId) => new LowHpEffect { Below = below, EffectId = effectId })
                .Where(effect => effect.EffectId != 0)
                .ToArray();
        }

        private static Transition[] ToTransitions(int[] codes)
        {
            return (codes ?? []).TakeWhile(code => code != 0).Select(code => (Transition)code).ToArray();
        }

        private static CharacterStats CreateStats(Original.CharacterInfoRecord row)
        {
            return new CharacterStats
            {
                Hp = row.MaxHp,
                Sp = row.MaxSp,
                MinAttack = row.MinAttack,
                MaxAttack = row.MaxAttack,
                Defense = row.Defense,
                PhysicalResist = row.PhysicalResist,
                HitRate = row.Hit,
                DodgeRate = row.Dodge,
                CriticalChance = row.Critical / PercentPerFraction,
                DropChanceBonus = row.MagicFind / PercentPerFraction,
                HpRecovery = row.HpRecovery,
                SpRecovery = row.SpRecovery,
                AttackSpeed = row.AttackSpeed > 0 ? AttackSpeedPerInterval / row.AttackSpeed : 0f,
                AttackRange = row.AttackDistance / CentimetresPerMetre,
                MoveSpeed = row.MoveSpeed / CentimetresPerMetre,
                GatheringSpeed = row.CollectSpeed,
                Strength = row.Strength,
                Agility = row.Agility,
                Accuracy = row.Accuracy,
                Constitution = row.Constitution,
                Spirit = row.Spirit,
                Luck = row.Luck,
            };
        }

        private static AiType ConvertAi(Original.CharacterInfoRecord row)
        {
            if (Enum.IsDefined(row.Ai))
            {
                return (AiType)row.Ai;
            }

            Log.Warning($"characterinfo {row.Id} '{row.Name}' has AI {(int)row.Ai}, which no server AI script runs, " +
                        "so it takes AI none");

            return AiType.None;
        }

        private static LootItem[] CreateLoot(int[] itemIds, int[] rates)
        {
            return ReadChances(itemIds, rates)
                .Select(item => new LootItem
                {
                    ItemId = item.Id, Chance = Math.Min(1f, PercentPerFraction / item.Rate),
                })
                .ToArray();
        }

        private static IEnumerable<Chance> ReadChances(int[] ids, int[] rates)
        {
            return (ids ?? [])
                .Zip(rates ?? [], (id, rate) => new Chance(id, rate))
                .TakeWhile(chance => chance.Id != EndOfList && chance.Rate != EndOfList)
                .Where(chance => chance.Id != 0);
        }

        private static StartingStats CreateStartingStats(Original.CharacterInfoRecord row)
        {
            return new StartingStats
            {
                Experience = row.Exp,
                NextLevelExperience = row.NextExp,
                Reputation = row.Fame,
                AttributePoints = row.Ap,
                SkillPoints = row.Tp,
                Gold = row.Gold,
            };
        }

        private record Chance(int Id, int Rate);

        private record PlayableCharacter(string Name, PortraitCamera Portrait);
    }
}
