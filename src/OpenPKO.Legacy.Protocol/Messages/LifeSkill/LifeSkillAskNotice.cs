using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.LifeSkill
{
    public class LifeSkillAskNotice
    {
        public LifeSkillAskNotice(int type, short result, string text)
        {
            Type = type;
            Result = result;
            Text = text ?? string.Empty;
        }

        public int Type { get; }

        public short Result { get; }

        public string Text { get; }

        public static LifeSkillAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadInt();
            var result = packet.ReadShort();

            return new LifeSkillAskNotice(type, result, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Type);
            packet.WriteShort(Result);
            packet.WriteString(Text);
        }
    }
}
