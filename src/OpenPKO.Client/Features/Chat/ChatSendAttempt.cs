using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Features.Chat;

public abstract record ChatSendAttempt;

public record OutgoingChatMessage(ChatTarget Target, string Text) : ChatSendAttempt;

public record SelectedPrivateMessageTab(PrivateMessageChatTab Tab) : ChatSendAttempt;

public abstract record ChatInputError : ChatSendAttempt;

public record ChannelLevelError(ChatChannel Channel, int RequiredLevel) : ChatInputError;
