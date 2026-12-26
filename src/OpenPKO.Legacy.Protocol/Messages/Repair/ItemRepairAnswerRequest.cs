using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Repair
{
    public class ItemRepairAnswerRequest
    {
        private const byte Yes = 1;

        private const byte No = 0;

        public ItemRepairAnswerRequest(bool isYes)
        {
            IsYes = isYes;
        }

        public bool IsYes { get; }

        public static ItemRepairAnswerRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new ItemRepairAnswerRequest(packet.ReadByte() != No);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsYes ? Yes : No);
        }
    }
}
