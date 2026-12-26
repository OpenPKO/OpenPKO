using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class FunctionItemRequest
    {
        public const ushort SubCommand = 303;

        public FunctionItemRequest(uint npcId, byte page, byte index)
        {
            NpcId = npcId;
            Page = page;
            Index = index;
        }

        public uint NpcId { get; }

        public byte Page { get; }

        public byte Index { get; }

        public static FunctionItemRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();

            if (subCommand != SubCommand)
            {
                throw new InvalidDataException(
                    $"A function item request carries sub-command {SubCommand}, and this one carries {subCommand}.");
            }

            var page = packet.ReadByte();

            return new FunctionItemRequest(npcId, page, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteByte(Page);
            packet.WriteByte(Index);
        }
    }
}
