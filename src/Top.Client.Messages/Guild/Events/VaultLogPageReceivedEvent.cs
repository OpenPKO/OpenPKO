using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record VaultLogPageReceivedEvent(IReadOnlyList<VaultLogEntry> Entries) : IServerEvent;
}
