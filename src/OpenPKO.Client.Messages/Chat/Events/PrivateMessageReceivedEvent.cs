namespace OpenPKO.Client.Messages.Chat.Events;

public record PrivateMessageReceivedEvent(string SenderName, string TargetName, string Text) : IServerEvent;
