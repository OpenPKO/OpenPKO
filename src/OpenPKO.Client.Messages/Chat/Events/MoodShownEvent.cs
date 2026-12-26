namespace OpenPKO.Client.Messages.Chat.Events;

public record MoodShownEvent(uint SpeakerWorldId, int Mood) : IServerEvent;
