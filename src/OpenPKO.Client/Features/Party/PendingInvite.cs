using System;

namespace OpenPKO.Client.Features.Party;

public record PendingInvite(InviteKind Kind, uint InviterId, string Name, DateTime ReceivedAt);
