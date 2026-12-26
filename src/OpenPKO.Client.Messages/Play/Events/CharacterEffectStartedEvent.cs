namespace OpenPKO.Client.Messages.Play.Events
{
    public record CharacterEffectStartedEvent(uint WorldId, int EffectId) : IServerEvent;
}
