using System;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters;

public static class ShipParts
{
    public static string?[] Select(ShipLook look, ShipTable shipTable, ShipPartTable shipPartTable)
    {
        var parts = new string?[ShipSlots.Count];

        if (shipTable.TryGetById(look.ShipId, out var ship))
        {
            parts[(int)ShipSlot.Hull] = FindPath(ship.HullPartId, shipPartTable);
        }
        else
        {
            Log.Warning($"ship {look.ShipId} is not in the ship table, the ship shows no hull");
        }

        parts[(int)ShipSlot.Bow] = FindPath(look.BowId, shipPartTable);

        if (shipPartTable.TryGetById(look.EngineId, out var engine))
        {
            parts[(int)ShipSlot.Engine] = engine.ModelPath;

            for (var propeller = 0; propeller < Math.Min(engine.PropellerPartIds.Length, ShipSlots.PropellerCount); propeller++)
            {
                parts[(int)ShipSlot.Propeller1 + propeller] = FindPath(engine.PropellerPartIds[propeller], shipPartTable);
            }
        }

        return parts;
    }

    private static string? FindPath(int partId, ShipPartTable shipPartTable)
    {
        return shipPartTable.TryGetById(partId, out var part) ? part.ModelPath : null;
    }
}
