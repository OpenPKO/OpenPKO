using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class CharacterStateMapper
    {
        private const int EndurePerDurability = 50;

        public static CharacterState ToCharacterState(ActorCreate actor,
            IReadOnlyList<CharacterAttribute> attributes)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (attributes == null)
            {
                throw new ArgumentNullException(nameof(attributes));
            }

            var values = ChangedAttributesMapper.ToChangedAttributes(attributes);

            return new CharacterState(
                actor.WorldId,
                (CharacterControlType)actor.ControlType,
                (int)actor.CharacterId,
                actor.Name,
                MapPointMapper.ToMapPoint(actor.Position),
                actor.Angle,
                (CharacterLifeState)actor.ExistState,
                actor.TeamLeaderId,
                actor.GuildId,
                actor.GuildName,
                actor.GuildMotto,
                actor.GuildPermission,
                values.Level ?? 0,
                values.Hp ?? 0,
                values.MaxHp ?? 0,
                values.Sp ?? 0,
                values.MaxSp ?? 0,
                values.Job ?? 0,
                values.Experience ?? 0,
                values.LevelThreshold ?? 0,
                values.NextLevelThreshold ?? 0,
                values.Gold ?? 0,
                values.MoveSpeed ?? 0f,
                ToCharacterLook(actor.Look),
                ToShipLook(actor.Look),
                actor.CommunityId,
                actor.CommunityName)
            {
                Side = actor.Side,
                PlayerKilling = ToPlayerKilling(actor.PkControl),
                Handle = actor.Handle,
                GmLevel = actor.GmLevel,
                StallName = actor.StallName,
                AttackTime = values.AttackTime ?? TimeSpan.Zero,
                SkillPoints = values.SkillPoints ?? 0,
                LifeSkillPoints = values.LifeSkillPoints ?? 0,
                StatPoints = values.StatPoints ?? 0,
                Fame = values.Fame ?? 0,
                RebirthLevel = values.RebirthLevel ?? 0,
                RebirthExperience = values.RebirthExperience ?? 0,
                Stats = values.Stats ?? ReadOnlyDictionary<CharacterStat, int>.Empty,
                BaseStats = values.BaseStats ?? ReadOnlyDictionary<CharacterStat, int>.Empty,
            };
        }

        public static PlayerKillingFlags ToPlayerKilling(byte pkControl)
        {
            return (PlayerKillingFlags)pkControl
                   & (PlayerKillingFlags.Own | PlayerKillingFlags.Map | PlayerKillingFlags.Guild);
        }

        public static CharacterLook? ToCharacterLook(LookInfo look)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            if (look.IsBoat)
            {
                return null;
            }

            var equipmentIds = new int[look.Links.Count];
            var durabilities = new int[look.Links.Count];
            var forgeParameters = new int[look.Links.Count];
            var energies = new int[look.Links.Count];

            for (var link = 0; link < equipmentIds.Length; link++)
            {
                equipmentIds[link] = look.Links[link].Id;
                durabilities[link] = look.Links[link].Endure[0] / EndurePerDurability;
                forgeParameters[link] = look.Links[link].Forge ?? 0;
                energies[link] = look.Links[link].Energy[1];
            }

            return new CharacterLook(look.HairId, equipmentIds, FairyMapper.ToFairy(look), durabilities,
                forgeParameters, look.IsItemDataSync ? null : energies);
        }

        public static ShipLook? ToShipLook(LookInfo look)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            return look.IsBoat ? new ShipLook(look.Boat.BoatId, look.Boat.Header, look.Boat.Engine) : null;
        }
    }
}
