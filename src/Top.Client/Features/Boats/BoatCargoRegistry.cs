using System.Collections.Generic;
using Top.Client.Messages.Inventory.Events;
using Top.Client.Messages.Play.Events;

namespace Top.Client.Features.Boats;

public class BoatCargoRegistry
{
    private readonly Dictionary<uint, BoatCargo> _cargoes = [];

    public void Load(MapEnteredEvent entered)
    {
        _cargoes.Clear();

        foreach (var (boatId, sync) in entered.BoatCargo)
        {
            FindOrAdd(boatId).Change(sync);
        }
    }

    public BoatCargo Change(BagChangedEvent changed)
    {
        var cargo = FindOrAdd(changed.WorldId);

        cargo.Change(changed.Sync);

        return cargo;
    }

    public BoatCargo FindOrAdd(uint boatId)
    {
        if (!_cargoes.TryGetValue(boatId, out var cargo))
        {
            cargo = new BoatCargo(boatId);
            _cargoes[boatId] = cargo;
        }

        return cargo;
    }
}
