using System;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Party
{
    public class PartyMemberVitals
    {
        public PartyMemberVitals(uint memberId, int hp, int maxHp, int sp, int maxSp, int level,
            LookInfo look)
        {
            MemberId = memberId;
            Hp = hp;
            MaxHp = maxHp;
            Sp = sp;
            MaxSp = maxSp;
            Level = level;
            Look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public uint MemberId { get; }

        public int Hp { get; }

        public int MaxHp { get; }

        public int Sp { get; }

        public int MaxSp { get; }

        public int Level { get; }

        public LookInfo Look { get; }

        public static PartyMemberVitals Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var memberId = packet.ReadUInt();
            var hp = packet.ReadInt();
            var maxHp = packet.ReadInt();
            var sp = packet.ReadInt();
            var maxSp = packet.ReadInt();
            var level = packet.ReadInt();

            return new PartyMemberVitals(memberId, hp, maxHp, sp, maxSp, level, LookInfo.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(MemberId);
            packet.WriteInt(Hp);
            packet.WriteInt(MaxHp);
            packet.WriteInt(Sp);
            packet.WriteInt(MaxSp);
            packet.WriteInt(Level);
            Look.Write(packet);
        }
    }
}
