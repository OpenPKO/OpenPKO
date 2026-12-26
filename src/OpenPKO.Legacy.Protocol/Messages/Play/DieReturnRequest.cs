using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class DieReturnRequest
    {
        public DieReturnRequest(byte reliveType)
        {
            ReliveType = reliveType;
        }

        public byte ReliveType { get; }

        public static DieReturnRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new DieReturnRequest(packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(ReliveType);
        }
    }
}
