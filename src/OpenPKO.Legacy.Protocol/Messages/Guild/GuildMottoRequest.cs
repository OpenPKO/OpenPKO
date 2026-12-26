using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMottoRequest
    {
        public GuildMottoRequest(string motto)
        {
            Motto = motto ?? throw new ArgumentNullException(nameof(motto));
        }

        public string Motto { get; }

        public static GuildMottoRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildMottoRequest(packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Motto);
        }
    }
}
