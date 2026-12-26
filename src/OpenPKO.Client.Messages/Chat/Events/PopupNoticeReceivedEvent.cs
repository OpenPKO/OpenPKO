namespace OpenPKO.Client.Messages.Chat.Events;

public record PopupNoticeReceivedEvent(string Text) : IServerEvent;
