using Top.Client.Messages;
using Top.Client.Messages.Repair.Events;
using Top.Legacy.Protocol.Messages.Repair;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Repair
{
    public static class ItemRepairAskDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            var notice = ItemRepairAskNotice.Read(packet);

            return new ItemRepairRequestedEvent(notice.ItemName, notice.Gold);
        }
    }
}
