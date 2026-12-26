using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public abstract class BeginActionRequest
    {
        private static readonly Dictionary<byte, Func<uint, uint, PacketReader, BeginActionRequest>> BodyReaders =
            new Dictionary<byte, Func<uint, uint, PacketReader, BeginActionRequest>>
            {
                [MoveRequest.Action] = MoveRequest.ReadBody,
                [SkillRequest.Action] = SkillRequest.ReadBody,
                [ItemPickRequest.Action] = ItemPickRequest.ReadBody,
                [ItemThrowRequest.Action] = ItemThrowRequest.ReadBody,
                [ItemUnfixRequest.Action] = ItemUnfixRequest.ReadBody,
                [ItemUseRequest.Action] = ItemUseRequest.ReadBody,
                [ItemMoveRequest.Action] = ItemMoveRequest.ReadBody,
                [ItemDeleteRequest.Action] = ItemDeleteRequest.ReadBody,
                [TemporaryKitbagDragRequest.Action] = TemporaryKitbagDragRequest.ReadBody,
                [BankMoveRequest.Action] = BankMoveRequest.ReadBody,
                [CloseBankRequest.Action] = CloseBankRequest.ReadBody,
                [GuildBankRequest.Action] = GuildBankRequest.ReadBody,
                [GuildBankLogPageRequest.Action] = GuildBankLogPageRequest.ReadBody,
                [GuildBankLogRequest.Action] = GuildBankLogRequest.ReadBody,
                [EventRequest.Action] = EventRequest.ReadBody,
                [SkillPoseRequest.Action] = SkillPoseRequest.ReadBody,
                [LeanRequest.Action] = LeanRequest.ReadBody,
                [StopStateRequest.Action] = StopStateRequest.ReadBody,
                [ShortcutRequest.Action] = ShortcutRequest.ReadBody,
            };

        protected BeginActionRequest(uint worldId, uint packetId)
        {
            WorldId = worldId;
            PacketId = packetId;
        }

        public uint WorldId { get; }

        public uint PacketId { get; }

        public abstract byte ActionType { get; }

        public static BeginActionRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var packetId = packet.ReadUInt();
            var actionType = packet.ReadByte();

            return BodyReaders.TryGetValue(actionType, out var readBody)
                ? readBody(worldId, packetId, packet)
                : new UnreadActionRequest(worldId, packetId, actionType);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteUInt(PacketId);
            packet.WriteByte(ActionType);
            WriteBody(packet);
        }

        protected abstract void WriteBody(PacketWriter packet);
    }
}
