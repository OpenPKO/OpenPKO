using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Repair.Events;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Repair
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
