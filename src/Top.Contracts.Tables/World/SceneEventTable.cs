using System.Collections.Generic;

namespace Top.Contracts.Tables.World
{
    public class SceneEventTable : Table<SceneEventEntry>
    {
        public const string Path = "tables/scene-events.json";

        public SceneEventTable(IEnumerable<SceneEventEntry> entries) : base(entries)
        {
        }
    }
}
