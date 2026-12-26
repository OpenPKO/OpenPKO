using Top.Client.Messages;
using Top.Client.Messages.Repair.Events;
using Top.Legacy.Protocol.Messages.Repair;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Repair
{
    public static class ItemRepairStartDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            BeginItemRepairNotice.Read(packet);

            return new ItemRepairStartedEvent();
        }
    }
}
