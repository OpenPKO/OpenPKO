using Top.Client.Messages.Chat;

namespace Top.Client.Features.Chat;

public record ChatTarget(ChatChannel Channel, string? PlayerName = null);
