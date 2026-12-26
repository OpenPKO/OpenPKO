using System;

namespace OpenPKO.Client.Messages.Guild.Data
{
    public record VaultLogEntry(DateTimeOffset Time, ushort ShortCharacterId, bool IsDeposit, int? ItemId,
        long Amount);
}
