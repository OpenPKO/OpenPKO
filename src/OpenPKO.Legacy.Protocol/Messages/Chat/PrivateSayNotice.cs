using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class PrivateSayNotice
    {
        public PrivateSayNotice(string senderName, string targetName, string text, uint color)
        {
            SenderName = senderName ?? throw new ArgumentNullException(nameof(senderName));
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Color = color;
        }

        public string SenderName { get; }

        public string TargetName { get; }

        public string Text { get; }

        public uint Color { get; }

        public static PrivateSayNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var senderName = packet.ReadString();
            var targetName = packet.ReadString();
            var text = packet.ReadString();

            return new PrivateSayNotice(senderName, targetName, text, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(SenderName);
            packet.WriteString(TargetName);
            packet.WriteString(Text);
            packet.WriteUInt(Color);
        }
    }
}
