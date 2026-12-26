namespace OpenPKO.Client.Messages.Ships.Data
{
    public record ShipBuild(
        string ShipTypeName,
        string HullName,
        ShipBuildPart? Bow,
        ShipBuildPart? Engine,
        ShipBuildPart Cannon,
        ShipBuildPart Component,
        ShipBuildStats Stats);
}
