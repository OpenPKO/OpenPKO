using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Cli.Features.Party;

public class PartyState
{
    private IReadOnlyList<PartyMember> _members = [];

    public PartyState(ScenarioSession session)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        session.Subscribe<LoginSucceededEvent>(_ => _members = []);
        session.Subscribe<DisconnectedEvent>(_ => _members = []);
        session.Subscribe<PartyChangedEvent>(changed => _members = changed.Members);
    }

    public IReadOnlyList<PartyMember> RequireMembersOf(CharacterState player)
    {
        return _members.Any(member => member.CharacterId == player.WorldId)
            ? _members
            : throw new StepFailedException($"{player.Name} is in no party");
    }
}
