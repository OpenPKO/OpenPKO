using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Chat
{
    public class SayNotice
    {
        public SayNotice(uint speakerId, string text, uint? color)
        {
            SpeakerId = speakerId;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Color = color;
        }

        public uint SpeakerId { get; }

        public string Text { get; }

        public uint? Color { get; }

        public static SayNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var speakerId = packet.ReadUInt();
            var text = packet.ReadString();

            return new SayNotice(speakerId, text, packet.Remaining >= sizeof(uint) ? packet.ReadUInt() : null);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(SpeakerId);
            packet.WriteString(Text);

            if (Color != null)
            {
                packet.WriteUInt(Color.Value);
            }
        }
    }
}
