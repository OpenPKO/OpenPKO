using System;
using System.Linq;
using OpenPKO.Client.LegacyBridge.Guild;
using OpenPKO.Client.LegacyBridge.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class ActionNoticeDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return ActionNotice.Read(packet) switch
            {
                MoveNotice notice => DecodeMove(notice.WorldId, notice.Move),
                SkillSourceNotice notice => DecodeSkillSource(notice),
                SkillTargetNotice notice => DecodeSkillTarget(notice),
                LookNotice notice => DecodeLook(notice.WorldId, notice.Look),
                KitbagNotice notice => new BagChangedEvent(notice.WorldId, BagSyncMapper.ToBagSync(notice.Kitbag)),
                TemporaryKitbagNotice notice => new TemporaryBagChangedEvent(BagSyncMapper.ToBagSync(notice.Kitbag)),
                BankNotice notice => new BankChangedEvent(BagSyncMapper.ToBagSync(notice.Kitbag)),
                GuildBankNotice notice => new VaultChangedEvent(BagSyncMapper.ToBagSync(notice.Kitbag)),
                GuildBankLogNotice notice => new VaultLogReceivedEvent(notice.EntryCount,
                    VaultLogMapper.ToEntries(notice.Page)),
                GuildBankLogPageNotice notice => new VaultLogPageReceivedEvent(VaultLogMapper.ToEntries(notice.Page)),
                ItemFailedNotice notice => new ItemActionFailedEvent(ItemActionFailureMapper.ToFailure(notice.Result)),
                ChangeCharacterNotice notice => new MainCharacterChangedEvent(notice.WorldId, notice.MainCharacterId),
                SkillPoseNotice notice => new CharacterRestChangedEvent(notice.WorldId, notice.Angle,
                    RestPoseMapper.IsResting(notice.Pose)),
                LeanNotice { State: LeanNotice.LeaningState } notice => new CharacterPostureChangedEvent(
                    notice.WorldId, PostureMapper.ToPosture(notice.Pose, notice.Angle, notice.Position, notice.Height)),
                PkControlNotice notice => new PlayerKillingChangedEvent(notice.WorldId,
                    CharacterStateMapper.ToPlayerKilling(notice.PkControl)),
                _ => null,
            };
        }

        private static IServerEvent? DecodeLook(uint worldId, LookInfo look)
        {
            if (CharacterStateMapper.ToShipLook(look) is { } shipLook)
            {
                return new ShipLookChangedEvent(worldId, shipLook);
            }

            if (look.IsItemDataSync)
            {
                return FairyMapper.ToFairyConditionChangedEvent(worldId, look);
            }

            return CharacterStateMapper.ToCharacterLook(look) is { } characterLook
                ? new CharacterLookChangedEvent(worldId, characterLook, EquipmentMapper.ToEquipment(look))
                : null;
        }

        private static CharacterHitEvent DecodeSkillTarget(SkillTargetNotice notice)
        {
            return new CharacterHitEvent(
                notice.WorldId,
                notice.Fire.SourceId,
                notice.Fire.SkillId,
                ToHitResult(notice.Target) with
                {
                    SkillStates = notice.Target.SkillStates?.States
                        .Select(state => new CharacterSkillState(state.Id, state.Level)).ToArray(),
                },
                notice.Source is { } source ? ToHitResult(source) : null,
                isCritical: notice.IsCritical,
                isMissed: notice.IsMissed,
                notice.KnockBackPosition is { } knockBackPosition
                    ? MapPointMapper.ToMapPoint(knockBackPosition)
                    : null)
            {
                FightId = notice.Fire.FightId,
                SourcePosition = MapPointMapper.ToMapPoint(notice.Fire.SourcePosition),
            };
        }

        private static CharacterCastEvent DecodeSkillSource(SkillSourceNotice notice)
        {
            var hasTarget = notice.TargetType is SkillSourceNotice.EntityTarget or SkillSourceNotice.PointTarget;

            return new CharacterCastEvent(
                notice.WorldId,
                notice.FightId,
                notice.SkillId,
                TimeSpan.FromMilliseconds(notice.SkillTime),
                notice.TargetType == SkillSourceNotice.EntityTarget ? notice.TargetId : null,
                hasTarget ? MapPointMapper.ToMapPoint(notice.TargetPosition) : null,
                (FightStates)(ushort)notice.FightState,
                ChangedAttributesMapper.ToChangedAttributes(notice.Attributes),
                notice.States.Select(state => new CharacterSkillState(state.Id, state.Level)).ToArray());
        }

        private static HitResult ToHitResult(FightResult result)
        {
            return new HitResult(result.IsDead, ChangedAttributesMapper.ToChangedAttributes(result.Attributes));
        }

        private static IServerEvent? DecodeMove(uint worldId, MoveInfo move)
        {
            if (move.Points.Count == 0)
            {
                return null;
            }

            return new CharacterMovedEvent(
                worldId,
                move.Points.Select(MapPointMapper.ToMapPoint).ToArray(),
                (MoveStates)move.State,
                move.StopState);
        }
    }
}
