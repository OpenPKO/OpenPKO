using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberPermission
    {
        public GuildMemberPermission(uint characterId, uint permission)
        {
            CharacterId = characterId;
            Permission = permission;
        }

        public uint CharacterId { get; }

        public uint Permission { get; }

        public static GuildMemberPermission Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var characterId = packet.ReadUInt();

            return new GuildMemberPermission(characterId, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(CharacterId);
            packet.WriteUInt(Permission);
        }
    }
}
