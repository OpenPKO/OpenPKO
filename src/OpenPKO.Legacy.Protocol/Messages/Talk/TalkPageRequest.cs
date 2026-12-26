using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class TalkPageRequest
    {
        public const ushort SubCommand = 302;

        public TalkPageRequest(uint npcId, byte command)
        {
            NpcId = npcId;
            Command = command;
        }

        public uint NpcId { get; }

        public byte Command { get; }

        public static TalkPageRequest Read(PacketReader packet)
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
                    $"A talk page request carries sub-command {SubCommand}, and this one carries {subCommand}.");
            }

            return new TalkPageRequest(npcId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteByte(Command);
        }
    }
}
