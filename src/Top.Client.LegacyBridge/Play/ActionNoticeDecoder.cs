using System;
using System.Linq;
using Top.Client.LegacyBridge.Inventory;
using Top.Client.Messages;
using Top.Client.Messages.Inventory.Events;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Characters;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
                SkillTargetNotice notice => DecodeSkillTarget(notice),
                LookNotice notice => DecodeLook(notice.WorldId, notice.Look),
                KitbagNotice notice => new BagChangedEvent(notice.WorldId, BagSyncMapper.ToBagSync(notice.Kitbag)),
                TemporaryKitbagNotice notice => new TemporaryBagChangedEvent(BagSyncMapper.ToBagSync(notice.Kitbag)),
                ItemFailedNotice notice => new ItemActionFailedEvent(ItemActionFailureMapper.ToFailure(notice.Result)),
                ChangeCharacterNotice notice => new MainCharacterChangedEvent(notice.WorldId, notice.MainCharacterId),
                SkillPoseNotice notice => new CharacterRestChangedEvent(notice.WorldId, notice.Angle,
                    RestPoseMapper.IsResting(notice.Pose)),
                LeanNotice { State: LeanNotice.LeaningState } notice => new CharacterPostureChangedEvent(
                    notice.WorldId, PostureMapper.ToPosture(notice.Pose, notice.Angle, notice.Position, notice.Height)),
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
                ToHitResult(notice.Target),
                notice.Source is { } source ? ToHitResult(source) : null,
                isCritical: notice.IsCritical,
                isMissed: notice.IsMissed,
                notice.KnockBackPosition is { } knockBackPosition
                    ? MapPointMapper.ToMapPoint(knockBackPosition)
                    : null);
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
