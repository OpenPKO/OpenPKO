using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeBoatSelectRequest
    {
        public const ushort SubCommand = 309;

        public const byte TradeType = 4;

        public TradeBoatSelectRequest(uint npcId, byte boatIndex)
        {
            NpcId = npcId;
            BoatIndex = boatIndex;
        }

        public uint NpcId { get; }

        public byte BoatIndex { get; }

        public static TradeBoatSelectRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();
            var tradeType = packet.ReadByte();

            if (subCommand != SubCommand || tradeType != TradeType)
            {
                throw new InvalidDataException(
                    $"A boat select carries sub-command {SubCommand} and trade type {TradeType}, and this one " +
                    $"carries {subCommand} and {tradeType}.");
            }

            return new TradeBoatSelectRequest(npcId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteByte(TradeType);
            packet.WriteByte(BoatIndex);
        }
    }
}
