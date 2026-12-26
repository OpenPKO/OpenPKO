using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Features.Guild;

public class GuildMemberList
{
    private List<GuildMember> _members = [];

    private List<GuildMember>? _pendingMembers;

    private GuildHeader? _pendingHeader;

    public GuildHeader? Header { get; private set; }

    public IReadOnlyList<GuildMember> Members => _members;

    public int OnlineCount => _members.Count(member => member.IsOnline);

    public bool ReceivePage(GuildMemberPageReceivedEvent listed)
    {
        if (listed.PageIndex == 0)
        {
            _pendingMembers = [];
            _pendingHeader = listed.Header;
        }

        if (_pendingMembers == null)
        {
            return false;
        }

        _pendingMembers.AddRange(listed.Members);

        if (!listed.IsLastPage)
        {
            return false;
        }

        _members = _pendingMembers;
        Header = _pendingHeader;
        _pendingMembers = null;
        _pendingHeader = null;

        return true;
    }

    public bool Add(GuildMember member)
    {
        if (Find(member.CharacterId) != null)
        {
            return false;
        }

        _members.Add(member);

        return true;
    }

    public bool Remove(uint characterId)
    {
        return _members.RemoveAll(member => member.CharacterId == characterId) > 0;
    }

    public bool ChangeOnline(uint characterId, bool isOnline)
    {
        return ChangeMember(characterId, member => member with { IsOnline = isOnline });
    }

    public bool ChangePermission(uint characterId, GuildPermissions permission)
    {
        return ChangeMember(characterId, member => member with { Permission = permission });
    }

    public void Clear()
    {
        _members = [];
        Header = null;
        _pendingMembers = null;
        _pendingHeader = null;
    }

    public GuildMember? Find(uint characterId)
    {
        return _members.Find(member => member.CharacterId == characterId);
    }

    public bool HasPermission(uint characterId, GuildPermissions permission)
    {
        return Find(characterId) is { } member && member.Permission.HasFlag(permission);
    }

    public bool IsLeader(uint characterId)
    {
        return Header?.LeaderId == characterId;
    }

    private bool ChangeMember(uint characterId, Func<GuildMember, GuildMember> change)
    {
        var index = _members.FindIndex(member => member.CharacterId == characterId);

        if (index < 0)
        {
            return false;
        }

        _members[index] = change(_members[index]);

        return true;
    }
}
