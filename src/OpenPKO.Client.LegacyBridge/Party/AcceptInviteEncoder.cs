using System;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class AcceptInviteEncoder
    {
        public static void Encode(AcceptInviteCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new PartyAccept(command.InviterId).Write(packet);
        }
    }
}
