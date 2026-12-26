using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeCanActionRequest
    {
        private const short CannotAct = 0;

        public static ItemForgeCanActionRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.ReadShort();

            return new ItemForgeCanActionRequest();
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteShort(CannotAct);
        }
    }
}
