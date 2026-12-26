using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class PrivateSayRequest
    {
        public PrivateSayRequest(string targetName, string text)
        {
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string TargetName { get; }

        public string Text { get; }

        public static PrivateSayRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var targetName = packet.ReadString();

            return new PrivateSayRequest(targetName, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(TargetName);
            packet.WriteString(Text);
        }
    }
}
