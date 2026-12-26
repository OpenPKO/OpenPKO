using System.Collections.Generic;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Features.Ships;

public class ShipCargoRegistry
{
    private readonly Dictionary<uint, ShipCargo> _cargoes = [];

    public void Load(MapEnteredEvent entered)
    {
        _cargoes.Clear();

        foreach (var (shipId, sync) in entered.ShipCargo)
        {
            FindOrAdd(shipId).Change(sync);
        }
    }

    public ShipCargo Change(BagChangedEvent changed)
    {
        var cargo = FindOrAdd(changed.WorldId);

        cargo.Change(changed.Sync);

        return cargo;
    }

    public ShipCargo FindOrAdd(uint shipId)
    {
        if (!_cargoes.TryGetValue(shipId, out var cargo))
        {
            cargo = new ShipCargo(shipId);
            _cargoes[shipId] = cargo;
        }

        return cargo;
    }
}
