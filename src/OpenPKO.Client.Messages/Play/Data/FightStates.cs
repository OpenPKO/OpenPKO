using System;

namespace OpenPKO.Client.Messages.Play.Data
{
    [Flags]
    public enum FightStates
    {
        None = 0,
        Stop = 0x0001,
        NoTarget = 0x0010,
        TargetOut = 0x0020,
        TargetImmune = 0x0040,
        Cancel = 0x0080,
        Dead = 0x0100,
        TargetDead = 0x0200,
        Off = 0x0400,
        NoExpend = 0x0800,
    }
}
