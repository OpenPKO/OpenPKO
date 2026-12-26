using System;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Events;

namespace OpenPKO.Client.Cli.Features.Party;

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
