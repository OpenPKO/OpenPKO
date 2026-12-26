namespace OpenPKO.Client.Messages.Chat.Events;

public record SystemMessageReceivedEvent(string Text) : IServerEvent;
