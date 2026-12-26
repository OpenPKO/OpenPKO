using System;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    /// <summary>
    /// The map edges where the server sends a ship to the next sea map.
    /// <br/> CCharacter::AfterStepMove (Character.cpp)
    /// </summary>
    [Flags]
    public enum SwitchEdges
    {
        None = 0,
        West = 1,
        East = 2,
    }
}
