using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class PartyInviteCancelDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var cancel = PartyInviteCancel.Read(packet);

            return new PartyInviteEndedEvent(cancel.InviterId, (PartyInviteEndReason)cancel.Reason);
        }
    }
}
