namespace OpenPKO.Client.Features.Chat;

public record ChatInput(ChatTarget Target, string Text, bool HasPrefix);
