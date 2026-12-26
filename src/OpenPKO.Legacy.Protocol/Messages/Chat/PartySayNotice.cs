using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class PartySayNotice
    {
        public PartySayNotice(uint senderId, string text, uint color)
        {
            SenderId = senderId;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Color = color;
        }

        public uint SenderId { get; }

        public string Text { get; }

        public uint Color { get; }

        public static PartySayNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var senderId = packet.ReadUInt();
            var text = packet.ReadString();

            return new PartySayNotice(senderId, text, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(SenderId);
            packet.WriteString(Text);
            packet.WriteUInt(Color);
        }
    }
}
