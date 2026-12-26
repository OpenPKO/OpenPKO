using System.Collections.Generic;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record VaultLogReceivedEvent(int EntryCount, IReadOnlyList<VaultLogEntry> Entries) : IServerEvent;
}
