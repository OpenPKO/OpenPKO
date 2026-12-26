using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Party
{
    public class PartyKick
    {
        public PartyKick(uint memberId)
        {
            MemberId = memberId;
        }

        public uint MemberId { get; }

        public static PartyKick Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new PartyKick(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(MemberId);
        }
    }
}
