using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.LifeSkill
{
    public class LifeSkillAnswerNotice
    {
        public LifeSkillAnswerNotice(int type, short runTime, string text)
        {
            Type = type;
            RunTime = runTime;
            Text = text ?? string.Empty;
        }

        public int Type { get; }

        public short RunTime { get; }

        public string Text { get; }

        public static LifeSkillAnswerNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadInt();
            var runTime = packet.ReadShort();

            return new LifeSkillAnswerNotice(type, runTime, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Type);
            packet.WriteShort(RunTime);
            packet.WriteString(Text);
        }
    }
}
