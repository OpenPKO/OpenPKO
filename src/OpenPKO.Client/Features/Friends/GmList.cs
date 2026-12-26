using System.Collections.Generic;
using OpenPKO.Client.Messages.Friends.Data;

namespace OpenPKO.Client.Features.Friends;

public class GmList
{
    private List<GmListMember> _members = [];

    public void Replace(IReadOnlyList<GmListMember> members)
    {
        _members = [..members];
    }

    public bool TryAdd(GmListMember member)
    {
        if (FindIndex(member.CharacterId) >= 0)
        {
            return false;
        }

        _members.Add(member);

        return true;
    }

    public GmListMember? Remove(uint characterId)
    {
        var index = FindIndex(characterId);

        if (index < 0)
        {
            return null;
        }

        var member = _members[index];
        _members.RemoveAt(index);

        return member;
    }

    public GmListMember? ChangeOnlineState(uint characterId, bool isOnline)
    {
        var index = FindIndex(characterId);

        if (index < 0)
        {
            return null;
        }

        _members[index] = _members[index] with { IsOnline = isOnline };

        return _members[index];
    }

    private int FindIndex(uint characterId)
    {
        return _members.FindIndex(member => member.CharacterId == characterId);
    }
}
