using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Legacy.Protocol.Messages.Play;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class VaultLogMapper
    {
        public static IReadOnlyList<VaultLogEntry> ToEntries(GuildBankLogPage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException(nameof(page));
            }

            return page.Entries.Select(ToEntry).ToArray();
        }

        private static VaultLogEntry ToEntry(GuildBankLogEntry entry)
        {
            var isItem = entry.Type is GuildBankLogEntry.ItemWithdrawal or GuildBankLogEntry.ItemDeposit;

            return new VaultLogEntry(
                DateTimeOffset.FromUnixTimeSeconds(entry.Time),
                unchecked((ushort)entry.CharacterId),
                entry.Type is GuildBankLogEntry.GoldDeposit or GuildBankLogEntry.ItemDeposit,
                isItem ? unchecked((int)entry.Value) : null,
                isItem ? entry.Count : entry.Value);
        }
    }
}
