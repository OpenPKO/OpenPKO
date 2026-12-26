namespace Top.Client.Messages.Chat.Events;

public record LocalMessageReceivedEvent(uint SpeakerWorldId, string Text) : IServerEvent;
