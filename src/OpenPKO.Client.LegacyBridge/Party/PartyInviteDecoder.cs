using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class PartyInviteDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var invite = PartyInvite.Read(packet);

            return new PartyInvitedEvent(invite.InviterId, invite.InviterName);
        }
    }
}
