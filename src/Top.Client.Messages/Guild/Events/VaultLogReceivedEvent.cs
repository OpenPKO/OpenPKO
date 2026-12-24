using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record VaultLogReceivedEvent(int EntryCount, IReadOnlyList<VaultLogEntry> Entries) : IServerEvent;
}
