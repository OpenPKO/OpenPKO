namespace OpenPKO.Conversion.Pipeline.Maps
{
    /// <summary>
    /// The server switches a ship to the next sea map when it comes nearer than
    /// the switch distance to a switch edge.
    /// <br/> CCharacter::AfterStepMove (Character.cpp)
    /// </summary>
    public static class SeaMapSwitch
    {
        public const float SwitchDistance = 50f;

        public static SwitchEdges FindEdges(string mapName)
        {
            return mapName.ToLowerInvariant() switch
            {
                "garner" => SwitchEdges.East,
                "magicsea" => SwitchEdges.West | SwitchEdges.East,
                "darkblue" => SwitchEdges.West,
                _ => SwitchEdges.None
            };
        }
    }
}
