using System;
using System.Linq;
using Top.Client.Cli.Core;
using Top.Client.Cli.Features.Waits;
using Top.Client.Messages;
using Top.Client.Messages.Account.Events;
using Top.Client.Messages.Events;
using Top.Client.Messages.Party.Commands;
using Top.Client.Messages.Party.Events;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Events;
using Top.Client.Messages.Trade.Commands;
using Top.Client.Messages.Trade.Events;

namespace Top.Client.Cli.Features.Party;

public class InviteState
{
    private readonly ScenarioSession _session;

    private OpenInvite? _invite;

    public InviteState(ScenarioSession session)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));

        _session.Subscribe<LoginSucceededEvent>(_ => _invite = null);
        _session.Subscribe<DisconnectedEvent>(_ => _invite = null);
        _session.Subscribe<PartyInvitedEvent>(invited => _invite = new OpenInvite(invited,
            $"the invite of {invited.InviterName}", new AcceptInviteCommand(invited.InviterId),
            new DeclineInviteCommand(invited.InviterId)));
        _session.Subscribe<FightInvitedEvent>(invited => _invite = new OpenInvite(invited,
            $"the fight invite of {invited.InviterSide.FirstOrDefault()?.Name}", new FightAnswerCommand(true),
            new FightAnswerCommand(false)));
        _session.Subscribe<TradeRequestedEvent>(requested => _invite = new OpenInvite(requested,
            $"the trade request of {FindName(requested.RequesterId)}",
            new AcceptTradeCommand(requested.Kind, requested.RequesterId), Decline: null));
        _session.Subscribe<PartyInviteEndedEvent>(ended =>
        {
            if (_invite?.Invited is PartyInvitedEvent invite && ended.InviterId == invite.InviterId)
            {
                _invite = null;
            }
        });
    }

    public string Answer(bool isAccepted)
    {
        var invite = _invite ?? throw new StepFailedException("no invite is open");

        _session.Events.RemoveThrough(invite.Invited,
            serverEvent => serverEvent is PartyInvitedEvent or FightInvitedEvent or TradeRequestedEvent);
        _invite = null;
        if ((isAccepted ? invite.Accept : invite.Decline) is { } answer)
        {
            _session.Send(answer);
        }

        return invite.Text;
    }

    private string FindName(uint worldId)
    {
        return _session.GetState<SightState>().FindName(worldId) ?? worldId.ToString();
    }

    private record OpenInvite(IServerEvent Invited, string Text, IServerCommand Accept, IServerCommand? Decline);
}
