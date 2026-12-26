using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class GuildMemberDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return packet.PeekByte() switch
            {
                GuildMemberSubType.Start => DecodeStart(GuildMemberStart.Read(packet)),
                GuildMemberSubType.Add => new GuildMemberAddedEvent(ToMember(GuildMemberAdd.Read(packet).Member)),
                GuildMemberSubType.Stop => DecodeStop(packet),
                GuildMemberSubType.Delete or GuildMemberSubType.Online or GuildMemberSubType.Offline =>
                    DecodeChange(GuildMemberChange.Read(packet)),
                _ => null
            };
        }

        private static GuildMemberPageReceivedEvent DecodeStart(GuildMemberStart start)
        {
            var header = start.Header is { } read
                ? new Messages.Guild.Data.GuildHeader(read.GuildId, read.GuildName, read.LeaderId)
                : null;

            return new GuildMemberPageReceivedEvent(start.PageIndex, header, start.Members.Select(ToMember).ToList(),
                start.IsLastPage);
        }

        private static GuildStoppedEvent DecodeStop(PacketReader packet)
        {
            GuildMemberStop.Read(packet);

            return new GuildStoppedEvent();
        }

        private static IServerEvent DecodeChange(GuildMemberChange change)
        {
            return change.SubType == GuildMemberSubType.Delete
                ? new GuildMemberRemovedEvent(change.CharacterId)
                : new GuildMemberOnlineChangedEvent(change.CharacterId, change.SubType == GuildMemberSubType.Online);
        }

        private static GuildMember ToMember(GuildMemberInfo member)
        {
            return new GuildMember(member.CharacterId, member.Name, member.Job, member.Level, member.IsOnline,
                (GuildPermissions)member.Permission);
        }
    }
}
