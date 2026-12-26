using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps shipinfo rows to ship entries: the name of the ship type, the ship character, the hull, and the part
    /// options that a ship builder offers, in the order of the row, because the server sends the index of each
    /// choice. The maximum stats are what the best choice of the parts gives, with the sum that the server makes
    /// for a ship (<c>CCharBoat::SyncAttr</c>): the ship, the hull, a bow, an engine with its propellers, a cannon
    /// and a component. The capacity comes from the ship only.
    /// </summary>
    public class ShipTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "ships";

        public string Path => ShipTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Ships?.Select(ship => new ShipEntry
            {
                Id = ship.Id,
                Name = ship.Name,
                CharacterId = ship.CharacterId,
                HullPartId = ship.HullId,
                BowPartIds = ship.HeadOptions ?? [],
                EnginePartIds = ship.EngineOptions ?? [],
                CannonPartIds = ship.CannonOptions ?? [],
                ComponentPartIds = ship.EquipmentOptions ?? [],
                MaximumStats = FindMaximumStats(ship),
            });
        }

        private ShipStats FindMaximumStats(ShipInfoRecord ship)
        {
            return new ShipStats
            {
                Attack = FindMaximum(ship, row => row.MaxAttack, part => part.MaxAttack),
                FiringSpeed = FindMaximum(ship, row => row.ReloadTime, part => part.ReloadTime),
                Durability = FindMaximum(ship, row => row.Endurance, part => part.Endurance),
                Defense = FindMaximum(ship, row => row.Defence, part => part.Defence),
                Fuel = FindMaximum(ship, row => row.Supply, part => part.Supply),
                FuelUsage = FindMaximum(ship, row => row.SupplyConsume, part => part.SupplyConsume),
                Speed = FindMaximum(ship, row => row.MoveSpeed, part => part.MoveSpeed),
                Capacity = ship.Capacity,
            };
        }

        private int FindMaximum(ShipInfoRecord ship, Func<ShipInfoRecord, int> shipStat,
            Func<ShipItemInfoRecord, int> partStat)
        {
            int PartValue(int partId)
            {
                return FindPart(partId) is { } part ? partStat(part) : 0;
            }

            int EngineValue(int engineId)
            {
                return PartValue(engineId) + (FindPart(engineId)?.Motors ?? []).Sum(PartValue);
            }

            return shipStat(ship) + PartValue(ship.HullId) + FindHighest(ship.HeadOptions, PartValue)
                   + FindHighest(ship.EngineOptions, EngineValue) + FindHighest(ship.CannonOptions, PartValue)
                   + FindHighest(ship.EquipmentOptions, PartValue);
        }

        private static int FindHighest(int[] options, Func<int, int> value)
        {
            return (options ?? []).Select(value).DefaultIfEmpty(0).Max();
        }

        private ShipItemInfoRecord FindPart(int partId)
        {
            return tables.ShipParts != null && tables.ShipParts.TryGetById(partId, out var part) ? part : null;
        }
    }
}
