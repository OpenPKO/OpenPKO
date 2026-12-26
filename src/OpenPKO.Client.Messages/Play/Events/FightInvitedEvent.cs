using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public record FightInvitedEvent(IReadOnlyList<FightMember> InviterSide, IReadOnlyList<FightMember> TargetSide)
        : IServerEvent;
}
