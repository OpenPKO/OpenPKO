using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Repair.Events;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Repair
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
