using System;
using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Features.Chat;

public abstract record ChatMessage(string? SenderName, string Text)
{
    public abstract ChatChannel Channel { get; }
}

public record ChannelChatMessage(ChatChannel Channel, string SenderName, string Text) : ChatMessage(SenderName, Text)
{
    public override ChatChannel Channel { get; } = Channel is ChatChannel.System or ChatChannel.PrivateMessage
        ? throw new ArgumentException($"a {Channel} message has its own type", nameof(Channel))
        : Channel;
}

public record SystemChatMessage(string Text) : ChatMessage(null, Text)
{
    public override ChatChannel Channel => ChatChannel.System;
}

public record PrivateChatMessage(string SenderName, string TargetName, string Text) : ChatMessage(SenderName, Text)
{
    public override ChatChannel Channel => ChatChannel.PrivateMessage;
}
