namespace Top.Client.Messages.Chat.Events;

public record PartyMessageReceivedEvent(uint SenderCharacterId, string Text) : IServerEvent;
