using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Features.Guild;

public class GuildState
{
    private List<GuildMember> _members = [];

    private List<GuildMember>? _pendingMembers;

    private GuildHeader? _header;

    private GuildHeader? _pendingHeader;

    public GuildState(ScenarioSession session)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        session.Subscribe<LoginSucceededEvent>(_ => Clear());
        session.Subscribe<DisconnectedEvent>(_ => Clear());
        session.Subscribe<GuildStoppedEvent>(_ => Clear());
        session.Subscribe<GuildMemberPageReceivedEvent>(ReceivePage);
        session.Subscribe<GuildMemberAddedEvent>(AddMember);
        session.Subscribe<GuildMemberRemovedEvent>(removed =>
            _members.RemoveAll(member => member.CharacterId == removed.CharacterId));
        session.Subscribe<GuildMemberPermissionChangedEvent>(changed => _members = _members
            .Select(member => member.CharacterId == changed.CharacterId
                ? member with { Permission = changed.Permission }
                : member)
            .ToList());
    }

    public GuildMember RequireMember(string name)
    {
        if (_header == null)
        {
            throw new StepFailedException("the character is in no guild");
        }

        return _members.Find(member => member.Name == name) ?? throw new StepFailedException(
            $"the guild has no member named {name}, only: {string.Join(", ", _members.Select(member => member.Name))}");
    }

    public bool IsLeader(GuildMember member)
    {
        return _header?.LeaderId == member.CharacterId;
    }

    private void AddMember(GuildMemberAddedEvent added)
    {
        if (!_members.Exists(member => member.CharacterId == added.Member.CharacterId))
        {
            _members.Add(added.Member);
        }
    }

    private void ReceivePage(GuildMemberPageReceivedEvent listed)
    {
        if (listed.PageIndex == 0)
        {
            _pendingMembers = [];
            _pendingHeader = listed.Header;
        }

        if (_pendingMembers == null)
        {
            return;
        }

        _pendingMembers.AddRange(listed.Members);

        if (!listed.IsLastPage)
        {
            return;
        }

        _members = _pendingMembers;
        _header = _pendingHeader;
        _pendingMembers = null;
        _pendingHeader = null;
    }

    private void Clear()
    {
        _members = [];
        _header = null;
        _pendingMembers = null;
        _pendingHeader = null;
    }
}
