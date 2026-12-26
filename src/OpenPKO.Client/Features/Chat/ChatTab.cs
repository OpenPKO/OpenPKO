using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Features.Chat;

public abstract record ChatTab
{
    public static readonly ChatTab All = new AllChatTab();

    public static readonly ChannelChatTab Party = new(ChatChannel.Party);

    public static readonly ChannelChatTab Guild = new(ChatChannel.Guild);

    public static readonly ChannelChatTab System = new(ChatChannel.System);

    public virtual ChatTarget? FixedTarget => null;

    public abstract bool Includes(ChatMessage message);
}

public record AllChatTab : ChatTab
{
    public override bool Includes(ChatMessage message)
    {
        return true;
    }
}

public record ChannelChatTab(ChatChannel Channel) : ChatTab
{
    public override ChatTarget? FixedTarget =>
        Channel is ChatChannel.Party or ChatChannel.Guild ? new ChatTarget(Channel) : null;

    public override bool Includes(ChatMessage message)
    {
        return message.Channel == Channel;
    }
}

public record PrivateMessageChatTab(string PlayerName) : ChatTab
{
    public override ChatTarget FixedTarget => new(ChatChannel.PrivateMessage, PlayerName);

    public override bool Includes(ChatMessage message)
    {
        return message is PrivateChatMessage privateMessage
            && (privateMessage.SenderName == PlayerName || privateMessage.TargetName == PlayerName);
    }
}
