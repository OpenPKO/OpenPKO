using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Friends.Data;
using OpenPKO.Client.Messages.Friends.Events;
using OpenPKO.Legacy.Protocol.Messages.Friends;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Friends
{
    public static class GmInfoDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var info = GmInfo.Read(packet);

            return info.Kind switch
            {
                GmInfo.Start => new GmListReceivedEvent(info.Entries
                    .Select(entry => new GmListMember(entry.Member.CharacterId, entry.Member.Name, entry.IsOnline))
                    .ToList()),
                GmInfo.Add => new GmLoggedInEvent(new GmListMember(info.Member.CharacterId, info.Member.Name, true)),
                GmInfo.Delete => new GmLoggedOutEvent(info.CharacterId),
                _ => new GmOnlineStateChangedEvent(info.CharacterId, info.Kind == GmInfo.Online),
            };
        }
    }
}
