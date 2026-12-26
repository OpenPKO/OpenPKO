using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class ScrollText
    {
        public ScrollText(string text, int count, uint color)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Count = count;
            Color = color;
        }

        public string Text { get; }

        public int Count { get; }

        public uint Color { get; }

        public static ScrollText Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var text = packet.ReadString();
            var count = packet.ReadInt();

            return new ScrollText(text, count, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Text);
            packet.WriteInt(Count);
            packet.WriteUInt(Color);
        }
    }
}
