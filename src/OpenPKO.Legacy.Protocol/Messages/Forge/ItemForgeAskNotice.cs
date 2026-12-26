using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeAskNotice
    {
        public ItemForgeAskNotice(byte type, int gold)
        {
            Type = type;
            Gold = gold;
        }

        public byte Type { get; }

        public int Gold { get; }

        public static ItemForgeAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();

            return new ItemForgeAskNotice(type, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteInt(Gold);
        }
    }
}
