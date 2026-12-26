using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.World
{
    public class SceneObjectTable : Table<SceneObjectEntry>
    {
        public const string Path = "tables/scene-objects.json";

        public SceneObjectTable(IEnumerable<SceneObjectEntry> entries) : base(entries)
        {
        }
    }
}
