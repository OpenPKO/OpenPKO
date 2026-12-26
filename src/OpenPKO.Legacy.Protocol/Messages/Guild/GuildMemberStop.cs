using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberStop
    {
        public static GuildMemberStop Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            GuildMemberSubType.Expect(packet, GuildMemberSubType.Stop, "guild member stop");

            return new GuildMemberStop();
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(GuildMemberSubType.Stop);
        }
    }
}
