using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class FailedActionDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = FailedActionNotice.Read(packet);

            return new ActionFailedEvent(notice.WorldId, notice.ActionType, (ActionFailureReason)notice.Reason);
        }
    }
}
