using System;
using System.Linq;
using Top.Client.Cli.Core;
using Top.Client.Messages;
using Top.Client.Messages.Account.Events;
using Top.Client.Messages.Events;
using Top.Client.Messages.Party.Commands;
using Top.Client.Messages.Party.Events;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Events;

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
            serverEvent => serverEvent is PartyInvitedEvent or FightInvitedEvent);
        _invite = null;
        _session.Send(isAccepted ? invite.Accept : invite.Decline);

        return invite.Text;
    }

    private record OpenInvite(IServerEvent Invited, string Text, IServerCommand Accept, IServerCommand Decline);
}
