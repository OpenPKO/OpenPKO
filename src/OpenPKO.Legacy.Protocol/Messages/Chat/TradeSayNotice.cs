using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class TradeSayNotice
    {
        public TradeSayNotice(string senderName, string text, uint color)
        {
            SenderName = senderName ?? throw new ArgumentNullException(nameof(senderName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Color = color;
        }

        public string SenderName { get; }

        public string Text { get; }

        public uint Color { get; }

        public static TradeSayNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var senderName = packet.ReadString();
            var text = packet.ReadString();

            return new TradeSayNotice(senderName, text, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(SenderName);
            packet.WriteString(Text);
            packet.WriteUInt(Color);
        }
    }
}
