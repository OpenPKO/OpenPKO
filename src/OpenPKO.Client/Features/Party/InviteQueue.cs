using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Features.Party;

public class InviteQueue
{
    // TODO: a server-declared value
    public const int InviteSeconds = 30;

    public const int MaxShownInvites = 2;

    private readonly List<PendingInvite> _invites = [];

    public IReadOnlyList<PendingInvite> Invites => _invites.Take(MaxShownInvites).ToList();

    public void AddInvite(InviteKind kind, uint inviterId, string name, DateTime receivedAt)
    {
        if (_invites.Any(invite => invite.Kind == kind && invite.InviterId == inviterId))
        {
            return;
        }

        _invites.Add(new PendingInvite(kind, inviterId, name, receivedAt));
    }

    public void RemoveInvite(InviteKind kind, uint inviterId)
    {
        _invites.RemoveAll(invite => invite.Kind == kind && invite.InviterId == inviterId);
    }

    public bool RemoveInvites(InviteKind kind)
    {
        return _invites.RemoveAll(invite => invite.Kind == kind) > 0;
    }

    public bool RemoveExpiredInvites(InviteKind kind, DateTime now)
    {
        var expiry = TimeSpan.FromSeconds(InviteSeconds);

        return _invites.RemoveAll(invite => invite.Kind == kind && now - invite.ReceivedAt >= expiry) > 0;
    }
}
