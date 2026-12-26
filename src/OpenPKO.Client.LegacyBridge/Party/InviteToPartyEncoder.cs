using System;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class InviteToPartyEncoder
    {
        public static void Encode(InviteToPartyCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new PartyInviteRequest(command.CharacterName).Write(packet);
        }
    }
}
