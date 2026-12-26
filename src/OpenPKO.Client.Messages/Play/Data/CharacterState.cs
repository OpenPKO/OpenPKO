using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Messages.Play.Data
{
    public record CharacterState
    {
        public CharacterState(uint worldId, CharacterControlType controlType, int typeId, string name,
            Vector2 position, int angle, CharacterLifeState lifeState, uint teamLeaderId, int guildId, string guildName,
            string guildMotto,
            int guildPermission, int level, int hp, int maxHp, int sp, int maxSp, int job,
            long experience, long levelThreshold, long nextLevelThreshold, long gold, float moveSpeed,
            CharacterLook? look, ShipLook? shipLook, uint ownerId, string ownerName)
        {
            WorldId = worldId;
            ControlType = controlType;
            TypeId = typeId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Position = position;
            Angle = angle;
            LifeState = lifeState;
            TeamLeaderId = teamLeaderId;
            GuildId = guildId;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            GuildMotto = guildMotto ?? throw new ArgumentNullException(nameof(guildMotto));
            GuildPermission = guildPermission;
            Level = level;
            Hp = hp;
            MaxHp = maxHp;
            Sp = sp;
            MaxSp = maxSp;
            Job = job;
            Experience = experience;
            LevelThreshold = levelThreshold;
            NextLevelThreshold = nextLevelThreshold;
            Gold = gold;
            MoveSpeed = moveSpeed;
            Look = look;
            ShipLook = shipLook;
            OwnerId = ownerId;
            OwnerName = ownerName ?? throw new ArgumentNullException(nameof(ownerName));
        }

        public uint WorldId { get; init; }

        public CharacterControlType ControlType { get; init; }

        public int TypeId { get; init; }

        public string Name { get; init; }

        public Vector2 Position { get; init; }

        public int Angle { get; init; }

        public CharacterLifeState LifeState { get; init; }

        public uint TeamLeaderId { get; init; }

        public int GuildId { get; init; }

        public string GuildName { get; init; }

        public string GuildMotto { get; init; }

        public int GuildPermission { get; init; }

        public int Level { get; init; }

        public int Hp { get; init; }

        public int MaxHp { get; init; }

        public int Sp { get; init; }

        public int MaxSp { get; init; }

        public int Job { get; init; }

        public long Experience { get; init; }

        public long LevelThreshold { get; init; }

        public long NextLevelThreshold { get; init; }

        public long Gold { get; init; }

        public float MoveSpeed { get; init; }

        public CharacterLook? Look { get; init; }

        public ShipLook? ShipLook { get; init; }

        public uint OwnerId { get; init; }

        public string OwnerName { get; init; }

        public string PlayerName => ShipLook != null ? OwnerName : Name;

        public string StallName { get; init; } = string.Empty;

        public int NpcType { get; init; }

        public NpcQuestMark QuestMark { get; init; }

        public int GmLevel { get; init; }

        public int Side { get; init; }

        public PlayerKillingFlags PlayerKilling { get; init; }

        public int Handle { get; init; }

        public TimeSpan AttackTime { get; init; }

        public int SkillPoints { get; init; }

        public int LifeSkillPoints { get; init; }

        public int StatPoints { get; init; }

        public int Fame { get; init; }

        public int RebirthLevel { get; init; }

        public long RebirthExperience { get; init; }

        public IReadOnlyDictionary<CharacterStat, int> Stats { get; init; } =
            ReadOnlyDictionary<CharacterStat, int>.Empty;

        public IReadOnlyDictionary<CharacterStat, int> BaseStats { get; init; } =
            ReadOnlyDictionary<CharacterStat, int>.Empty;

        public bool IsResting { get; init; }

        public CharacterPosture? Posture { get; init; }

        public bool IsDead => LifeState is CharacterLifeState.Dying or CharacterLifeState.Reviving
            or CharacterLifeState.Dead;

        public bool IsResource => ControlType is >= CharacterControlType.MonsterTree
            and <= CharacterControlType.MonsterDeadShip;

        public bool IsNpc => ControlType == CharacterControlType.Npc;

        public bool IsTeamLeader => TeamLeaderId != 0 && TeamLeaderId == OwnerId;

        public bool HasGuildLeaderMark =>
            GuildId != 0 && ((GuildPermissions)GuildPermission).HasFlag(GuildPermissions.LeaderMark);

        public bool IsOwnedBy(CharacterState player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            return OwnerId == player.WorldId;
        }

        public bool IsTeamMateOf(CharacterState player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            return player.TeamLeaderId != 0 && TeamLeaderId == player.TeamLeaderId;
        }
    }
}
