using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Repair
{
    public class ItemRepairAskNotice
    {
        public ItemRepairAskNotice(string itemName, int gold)
        {
            ItemName = itemName ?? throw new ArgumentNullException(nameof(itemName));
            Gold = gold;
        }

        public string ItemName { get; }

        public int Gold { get; }

        public static ItemRepairAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var itemName = packet.ReadString();

            return new ItemRepairAskNotice(itemName, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(ItemName);
            packet.WriteInt(Gold);
        }
    }
}
