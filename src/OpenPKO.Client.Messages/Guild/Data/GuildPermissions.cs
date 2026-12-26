using System;

namespace OpenPKO.Client.Messages.Guild.Data
{
    [Flags]
    public enum GuildPermissions : uint
    {
        None = 0,
        Speak = 1,
        Manage = 2,
        ViewVault = 4,
        Deposit = 8,
        Take = 16,
        Recruit = 32,
        Kick = 64,
        Motto = 128,
        Attributes = 256,
        Enter = 512,
        Place = 1024,
        Remove = 2048,
        Disband = 4096,
        LeaderMark = 8192,
    }
}
