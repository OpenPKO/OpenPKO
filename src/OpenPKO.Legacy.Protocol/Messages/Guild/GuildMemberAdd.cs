using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberAdd
    {
        public GuildMemberAdd(GuildMemberInfo member)
        {
            Member = member ?? throw new ArgumentNullException(nameof(member));
        }

        public GuildMemberInfo Member { get; }

        public static GuildMemberAdd Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            GuildMemberSubType.Expect(packet, GuildMemberSubType.Add, "guild member add");

            return new GuildMemberAdd(GuildMemberInfo.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(GuildMemberSubType.Add);
            Member.Write(packet);
        }
    }
}
