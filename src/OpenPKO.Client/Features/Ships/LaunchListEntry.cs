using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages.Ships.Data;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Ships;

public record LaunchListEntry(string Name, DockShipState? State, CharacterState? OwnShip)
{
    public bool IsSunk => State == DockShipState.Sunk;

    public bool CanSelect(DockListType listType)
    {
        return listType == DockListType.Salvage || !IsSunk;
    }

    public static IReadOnlyList<LaunchListEntry> Match(IReadOnlyList<DockShip> ships,
        IReadOnlyList<CharacterState> ownShips)
    {
        var taken = new HashSet<CharacterState>(ReferenceEqualityComparer.Instance);

        return ships.Select(ship =>
        {
            var ownShip = ownShips.FirstOrDefault(candidate => candidate.Name == ship.Name && !taken.Contains(candidate));

            if (ownShip != null)
            {
                taken.Add(ownShip);
            }

            return new LaunchListEntry(ship.Name, ship.State, ownShip);
        }).ToArray();
    }
}
