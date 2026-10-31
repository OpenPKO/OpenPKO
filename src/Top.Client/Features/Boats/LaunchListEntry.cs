using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages.Boats.Data;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Boats;

public record LaunchListEntry(string Name, DockBoatState? State, CharacterState? OwnBoat)
{
    public bool IsSunk => State == DockBoatState.Sunk;

    public bool CanSelect(DockListType listType)
    {
        return listType == DockListType.Salvage || !IsSunk;
    }

    public static IReadOnlyList<LaunchListEntry> Match(IReadOnlyList<DockBoat> boats,
        IReadOnlyList<CharacterState> ownBoats)
    {
        var taken = new HashSet<CharacterState>(ReferenceEqualityComparer.Instance);

        return boats.Select(boat =>
        {
            var ownBoat = ownBoats.FirstOrDefault(candidate => candidate.Name == boat.Name && !taken.Contains(candidate));

            if (ownBoat != null)
            {
                taken.Add(ownBoat);
            }

            return new LaunchListEntry(boat.Name, boat.State, ownBoat);
        }).ToArray();
    }
}
