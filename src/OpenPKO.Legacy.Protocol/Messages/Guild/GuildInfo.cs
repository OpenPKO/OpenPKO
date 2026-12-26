using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildInfo
    {
        public GuildInfo(uint worldId, int guildId, string guildName, string guildMotto, int guildPermission)
        {
            WorldId = worldId;
            GuildId = guildId;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            GuildMotto = guildMotto ?? throw new ArgumentNullException(nameof(guildMotto));
            GuildPermission = guildPermission;
        }

        public uint WorldId { get; }

        public int GuildId { get; }

        public string GuildName { get; }

        public string GuildMotto { get; }

        public int GuildPermission { get; }

        public static GuildInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var guildId = packet.ReadInt();
            var guildName = packet.ReadString();
            var guildMotto = packet.ReadString();

            return new GuildInfo(worldId, guildId, guildName, guildMotto, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteInt(GuildId);
            packet.WriteString(GuildName);
            packet.WriteString(GuildMotto);
            packet.WriteInt(GuildPermission);
        }
    }
}
