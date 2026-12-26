using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Guild
{
    public class GuildApplyRequest
    {
        public GuildApplyRequest(int guildId)
        {
            GuildId = guildId;
        }

        public int GuildId { get; }

        public static GuildApplyRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildApplyRequest(packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(GuildId);
        }
    }
}
