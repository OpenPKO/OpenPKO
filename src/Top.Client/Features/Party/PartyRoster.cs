using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages.Party.Events;

namespace Top.Client.Features.Party;

public class PartyRoster(uint playerId)
{
    private List<PartyRosterMember> _members = [];

    private uint? _leaderId;

    public IReadOnlyList<PartyRosterMember> Members => _members;

    public bool IsPlayerLeader => _leaderId == playerId;

    public void ChangeMembers(PartyChangedEvent changed)
    {
        if (changed.Members.All(member => member.CharacterId != playerId))
        {
            _members = [];
            _leaderId = null;

            return;
        }

        var leaderId = changed.Members[0].CharacterId;

        _members = changed.Members
            .Where(member => member.CharacterId != playerId)
            .Select(member => new PartyRosterMember(member.CharacterId, member.Name,
                member.CharacterId == leaderId, FindMember(member.CharacterId)?.Vitals))
            .ToList();
        _leaderId = leaderId;
    }

    public void ChangeVitals(PartyMemberVitalsChangedEvent changed)
    {
        ChangeMember(changed.MemberId, member => member with { Vitals = changed.Vitals });
    }

    public bool ChangeHealth(uint characterId, int health)
    {
        return FindMember(characterId)?.Vitals is { } vitals
               && ChangeMember(characterId, member => member with { Vitals = vitals with { Health = health } });
    }

    private bool ChangeMember(uint characterId, Func<PartyRosterMember, PartyRosterMember> change)
    {
        var index = _members.FindIndex(member => member.CharacterId == characterId);

        if (index < 0)
        {
            return false;
        }

        _members[index] = change(_members[index]);

        return true;
    }

    private PartyRosterMember? FindMember(uint characterId)
    {
        return _members.Find(member => member.CharacterId == characterId);
    }
}
