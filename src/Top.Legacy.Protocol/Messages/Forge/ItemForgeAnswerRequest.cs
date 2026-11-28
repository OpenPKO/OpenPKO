using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeAnswerRequest
    {
        private const byte Yes = 1;

        private const byte No = 0;

        public ItemForgeAnswerRequest(bool isYes)
        {
            IsYes = isYes;
        }

        public bool IsYes { get; }

        public static ItemForgeAnswerRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new ItemForgeAnswerRequest(packet.ReadByte() != No);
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
