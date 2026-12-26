namespace OpenPKO.Client.Messages.Guild.Events;

public record CharacterGuildChangedEvent(uint WorldId, int GuildId, string GuildName, string GuildMotto,
    int GuildPermission) : IServerEvent;
