using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildKickRequest
    {
        public GuildKickRequest(uint characterId)
        {
            CharacterId = characterId;
        }

        public uint CharacterId { get; }

        public static GuildKickRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildKickRequest(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(CharacterId);
        }
    }
}
