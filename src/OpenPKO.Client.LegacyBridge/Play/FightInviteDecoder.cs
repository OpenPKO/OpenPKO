using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class FightInviteDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = TeamFightAskNotice.Read(packet);

            return new FightInvitedEvent(ToFightMembers(notice.SideOne), ToFightMembers(notice.SideTwo));
        }

        private static FightMember[] ToFightMembers(IReadOnlyList<TeamFightMember> members)
        {
            return members
                .Select(member => new FightMember(member.Name, member.Level, member.JobName, member.FightCount,
                    member.VictoryCount))
                .ToArray();
        }
    }
}
