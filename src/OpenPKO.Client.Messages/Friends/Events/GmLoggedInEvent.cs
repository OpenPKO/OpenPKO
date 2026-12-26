using System;
using OpenPKO.Client.Messages.Friends.Data;

namespace OpenPKO.Client.Messages.Friends.Events
{
    public class GmLoggedInEvent : IServerEvent
    {
        public GmLoggedInEvent(GmListMember member)
        {
            Member = member ?? throw new ArgumentNullException(nameof(member));
        }

        public GmListMember Member { get; }
    }
}
