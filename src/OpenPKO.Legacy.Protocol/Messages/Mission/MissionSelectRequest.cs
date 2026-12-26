using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionSelectRequest
    {
        public const ushort SubCommand = 322;
        public const byte Select = 4;

        public MissionSelectRequest(uint npcId, byte index)
        {
            NpcId = npcId;
            Index = index;
        }

        public uint NpcId { get; }

        public byte Index { get; }

        public static MissionSelectRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();
            var command = packet.ReadByte();

            if (subCommand != SubCommand || command != Select)
            {
                throw new InvalidDataException(
                    $"A mission select request carries sub-command {SubCommand} and command {Select}, and this one " +
                    $"carries {subCommand} and {command}.");
            }

            return new MissionSelectRequest(npcId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteByte(Select);
            packet.WriteByte(Index);
        }
    }
}
