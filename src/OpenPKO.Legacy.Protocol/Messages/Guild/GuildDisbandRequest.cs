using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildDisbandRequest
    {
        public GuildDisbandRequest(string password)
        {
            Password = password ?? throw new ArgumentNullException(nameof(password));
        }

        public string Password { get; }

        public static GuildDisbandRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildDisbandRequest(packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Password);
        }
    }
}
