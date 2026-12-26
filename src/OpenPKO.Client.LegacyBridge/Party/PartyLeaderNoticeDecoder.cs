using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class PartyLeaderNoticeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = PartyLeaderNotice.Read(packet);

            return new CharacterTeamLeaderChangedEvent(notice.WorldId, notice.LeaderId);
        }
    }
}
