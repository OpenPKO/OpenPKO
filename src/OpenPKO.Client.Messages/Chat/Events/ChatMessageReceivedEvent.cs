namespace OpenPKO.Client.Messages.Chat.Events;

public record ChatMessageReceivedEvent(ChatChannel Channel, string SenderName, string Text) : IServerEvent;
