using System;
using System.Linq;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Features.Ships;

public class ShipBuildDraft(ShipBuild build, ShipEntry? ship)
{
    public const int MinimumNameLength = 2;

    public const int MaximumNameLength = 16;

    public ShipBuild Build { get; private set; } = build;

    public ShipBuild StartBuild { get; } = build;

    public ShipEntry? Ship { get; } = ship;

    public ShipLook? Look => Ship == null
        ? null
        : new ShipLook(Ship.Id, FindPart(Ship.BowPartIds, Build.Bow), FindPart(Ship.EnginePartIds, Build.Engine));

    public static ShipBuildDraft Start(ShipBuild build, ShipTable ships)
    {
        return new ShipBuildDraft(build, ships.FirstOrDefault(ship => ship.Name == build.ShipTypeName));
    }

    public static bool IsValidName(string name)
    {
        return name.Length is >= MinimumNameLength and <= MaximumNameLength;
    }

    public void Change(ShipBuild changed)
    {
        Build = changed;
    }

    public bool CanChange(ShipBuildSlot slot)
    {
        return slot switch
        {
            ShipBuildSlot.Hull => false,
            ShipBuildSlot.Engine => Build.Engine != null && HasChoice(Ship?.EnginePartIds),
            ShipBuildSlot.Bow => Build.Bow != null && HasChoice(Ship?.BowPartIds),
            ShipBuildSlot.Cannon => HasChoice(Ship?.CannonPartIds),
            ShipBuildSlot.Component => HasChoice(Ship?.ComponentPartIds),
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, null)
        };
    }

    public string FindPartName(ShipBuildSlot slot)
    {
        return slot == ShipBuildSlot.Hull ? Build.HullName : PartOf(Build, slot)?.Name ?? string.Empty;
    }

    public bool IsChanged(ShipBuildSlot slot)
    {
        return slot != ShipBuildSlot.Hull && PartOf(Build, slot) != PartOf(StartBuild, slot);
    }

    public ChangeShipBuildCommand CreateStepCommand(ShipBuildSlot slot, int direction)
    {
        int IndexOf(ShipBuildSlot part, ShipBuildPart? current)
        {
            return (current?.Index ?? 0) + (part == slot ? direction : 0);
        }

        return new ChangeShipBuildCommand(IndexOf(ShipBuildSlot.Bow, Build.Bow),
            IndexOf(ShipBuildSlot.Engine, Build.Engine), IndexOf(ShipBuildSlot.Cannon, Build.Cannon),
            IndexOf(ShipBuildSlot.Component, Build.Component));
    }

    public BuildShipCommand? CreateBuildCommand(string name)
    {
        return IsValidName(name)
            ? new BuildShipCommand(name, Build.Bow?.Index ?? 0, Build.Engine?.Index ?? 0, Build.Cannon.Index,
                Build.Component.Index)
            : null;
    }

    private static ShipBuildPart? PartOf(ShipBuild build, ShipBuildSlot slot)
    {
        return slot switch
        {
            ShipBuildSlot.Engine => build.Engine,
            ShipBuildSlot.Bow => build.Bow,
            ShipBuildSlot.Cannon => build.Cannon,
            ShipBuildSlot.Component => build.Component,
            _ => null
        };
    }

    private static bool HasChoice(int[]? partIds)
    {
        return partIds == null || partIds.Length > 1;
    }

    private static int FindPart(int[] partIds, ShipBuildPart? part)
    {
        return part != null && part.Index >= 0 && part.Index < partIds.Length ? partIds[part.Index] : 0;
    }
}
