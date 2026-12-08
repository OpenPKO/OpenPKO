using System;
using Top.Client.Messages;
using Top.Client.Messages.Stall.Events;
using Top.Legacy.Protocol.Messages.Account;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Stall
{
    public static class GateDisconnectDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = GateDisconnectNotice.Read(packet);

            return notice.Reason == GateDisconnectNotice.OfflineModeReason ? new OfflineModeStartedEvent() : null;
        }
    }
}
