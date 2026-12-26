using System;

namespace OpenPKO.Client.Messages.Play.Data
{
    [Flags]
    public enum PlayerKillingFlags
    {
        None = 0,
        Own = 1,
        Map = 2,
        Guild = 4,
    }
}
