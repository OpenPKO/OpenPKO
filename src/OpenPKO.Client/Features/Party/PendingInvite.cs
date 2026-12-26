using System;

namespace Top.Client.Features.Party;

public record PendingInvite(InviteKind Kind, uint InviterId, string Name, DateTime ReceivedAt);
