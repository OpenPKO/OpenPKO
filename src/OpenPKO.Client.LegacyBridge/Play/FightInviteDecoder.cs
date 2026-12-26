using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
