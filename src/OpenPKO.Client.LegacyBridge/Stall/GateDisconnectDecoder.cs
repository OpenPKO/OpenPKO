using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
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
