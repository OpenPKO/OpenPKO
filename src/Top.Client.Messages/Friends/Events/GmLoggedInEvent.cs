using System;
using Top.Client.Messages.Friends.Data;

namespace Top.Client.Messages.Friends.Events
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
