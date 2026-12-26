namespace OpenPKO.Client.Messages.Chat.Events;

public record BroadcastReceivedEvent(string Text) : IServerEvent;
