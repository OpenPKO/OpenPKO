using System.Collections.Generic;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Events
{
    public record FightInvitedEvent(IReadOnlyList<FightMember> InviterSide, IReadOnlyList<FightMember> TargetSide)
        : IServerEvent;
}
