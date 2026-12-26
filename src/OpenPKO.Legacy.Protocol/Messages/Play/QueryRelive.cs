using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class QueryRelive
    {
        public QueryRelive(uint worldId, string text, byte reliveType)
        {
            WorldId = worldId;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            ReliveType = reliveType;
        }

        public uint WorldId { get; }

        public string Text { get; }

        public byte ReliveType { get; }

        public static QueryRelive Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var text = packet.ReadString();

            return new QueryRelive(worldId, text, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteString(Text);
            packet.WriteByte(ReliveType);
        }
    }
}
