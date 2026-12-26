using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class Broadcast
    {
        public Broadcast(string senderName, string text)
        {
            SenderName = senderName ?? throw new ArgumentNullException(nameof(senderName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string SenderName { get; }

        public string Text { get; }

        public static Broadcast Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var senderName = packet.ReadString();

            return new Broadcast(senderName, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(SenderName);
            packet.WriteString(Text);
        }
    }
}
