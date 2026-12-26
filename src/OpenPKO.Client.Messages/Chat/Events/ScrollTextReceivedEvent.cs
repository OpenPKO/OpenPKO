namespace OpenPKO.Client.Messages.Chat.Events;

public record ScrollTextReceivedEvent(string Text, int Count) : IServerEvent;
