using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Features.Chat;

public record ChatTarget(ChatChannel Channel, string? PlayerName = null);
