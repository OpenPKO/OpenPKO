using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildHeader
    {
        public GuildHeader(int guildId, string guildName, uint leaderId)
        {
            GuildId = guildId;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            LeaderId = leaderId;
        }

        public int GuildId { get; }

        public string GuildName { get; }

        public uint LeaderId { get; }

        public static GuildHeader Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var guildId = packet.ReadInt();
            var guildName = packet.ReadString();

            return new GuildHeader(guildId, guildName, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(GuildId);
            packet.WriteString(GuildName);
            packet.WriteUInt(LeaderId);
        }
    }
}
