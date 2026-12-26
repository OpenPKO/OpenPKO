using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps the shipiteminfo rows that show on a ship to ship part entries:
    /// the model of a hull, a bow or an engine, and the propellers an
    /// engine turns. A part with no model and no propeller, such as a cannon
    /// or a component, never changes what a ship shows and is left out.
    /// </summary>
    public class ShipPartTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "ship-parts";

        public string Path => ShipPartTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.ShipParts?
                .Where(IsShown)
                .Select(part => new ShipPartEntry
                {
                    Id = part.Id,
                    ModelPath = ClientTables.FindShipModule(part) is { } module
                        ? OutputPaths.ModelContentPath(ContentKind.Machine, module)
                        : null,
                    PropellerPartIds = (part.Motors ?? []).Where(propeller => propeller != 0).ToArray(),
                });
        }

        private static bool IsShown(ShipItemInfoRecord part)
        {
            return ClientTables.FindShipModule(part) != null || (part.Motors ?? []).Any(propeller => propeller != 0);
        }
    }
}
