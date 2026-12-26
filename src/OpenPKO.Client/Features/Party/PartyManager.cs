using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Party.Events;

namespace OpenPKO.Client.Features.Party;

public class PartyManager(uint playerId)
{
    private List<PartyMember> _members = [];

    private uint? _leaderId;

    private string? _playerName;

    public IReadOnlyList<PartyMember> Members => _members;

    public bool IsPlayerLeader => _leaderId == playerId;

    public void ChangeMembers(PartyChangedEvent changed)
    {
        if (changed.Members.All(member => member.CharacterId != playerId))
        {
            _members = [];
            _leaderId = null;
            _playerName = null;

            return;
        }

        var leaderId = changed.Members[0].CharacterId;

        _members = changed.Members
            .Where(member => member.CharacterId != playerId)
            .Select(member => new PartyMember(member.CharacterId, member.Name,
                member.CharacterId == leaderId, FindMember(member.CharacterId)?.Vitals))
            .ToList();
        _leaderId = leaderId;
        _playerName = changed.Members.First(member => member.CharacterId == playerId).Name;
    }

    public string? FindName(uint characterId)
    {
        return characterId == playerId ? _playerName : FindMember(characterId)?.Name;
    }

    public void ChangeVitals(PartyMemberVitalsChangedEvent changed)
    {
        ChangeMember(changed.MemberId, member => member with { Vitals = changed.Vitals });
    }

    public bool ChangeHp(uint characterId, int hp)
    {
        return FindMember(characterId)?.Vitals is { } vitals
               && ChangeMember(characterId, member => member with { Vitals = vitals with { Hp = hp } });
    }

    private bool ChangeMember(uint characterId, Func<PartyMember, PartyMember> change)
    {
        var index = _members.FindIndex(member => member.CharacterId == characterId);

        if (index < 0)
        {
            return false;
        }

        _members[index] = change(_members[index]);

        return true;
    }

    private PartyMember? FindMember(uint characterId)
    {
        return _members.Find(member => member.CharacterId == characterId);
    }
}
