namespace OpenPKO.Client.Messages.Chat.Events;

public record ScreenNoticeReceivedEvent(string Text) : IServerEvent;
