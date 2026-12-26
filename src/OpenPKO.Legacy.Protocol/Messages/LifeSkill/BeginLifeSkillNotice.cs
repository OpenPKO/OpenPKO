using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.LifeSkill
{
    public class BeginLifeSkillNotice
    {
        public BeginLifeSkillNotice(int type)
        {
            Type = type;
        }

        public int Type { get; }

        public static BeginLifeSkillNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new BeginLifeSkillNotice(packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Type);
        }
    }
}
