using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Friends.Data;

namespace OpenPKO.Client.Messages.Friends.Events
{
    public class GmListReceivedEvent : IServerEvent
    {
        public GmListReceivedEvent(IReadOnlyList<GmListMember> members)
        {
            Members = members ?? throw new ArgumentNullException(nameof(members));
        }

        public IReadOnlyList<GmListMember> Members { get; }
    }
}
