using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class TalkPage
    {
        public TalkPage(uint npcId, byte command, string text)
        {
            NpcId = npcId;
            Command = command;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public uint NpcId { get; }

        public byte Command { get; }

        public string Text { get; }

        public static TalkPage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var command = packet.ReadByte();

            return new TalkPage(npcId, command, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(Command);
            packet.WriteString(Text);
        }
    }
}
