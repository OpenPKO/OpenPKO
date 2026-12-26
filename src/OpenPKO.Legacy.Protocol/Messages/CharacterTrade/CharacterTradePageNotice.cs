using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradePageNotice
    {
        public const ushort SubCommand = 815;

        public CharacterTradePageNotice(byte type, uint acceptorId, uint requesterId)
        {
            Type = type;
            AcceptorId = acceptorId;
            RequesterId = requesterId;
        }

        public byte Type { get; }

        public uint AcceptorId { get; }

        public uint RequesterId { get; }

        public static CharacterTradePageNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade page notice");

            var type = packet.ReadByte();
            var acceptorId = packet.ReadUInt();

            return new CharacterTradePageNotice(type, acceptorId, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteByte(Type);
            packet.WriteUInt(AcceptorId);
            packet.WriteUInt(RequesterId);
        }
    }
}
