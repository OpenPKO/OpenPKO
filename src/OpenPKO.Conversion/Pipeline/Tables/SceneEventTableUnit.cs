using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps objevent rows to scene event entries: how the client triggers the event, the cursor it shows and who can
    /// use it.
    /// </summary>
    public class SceneEventTableUnit(ClientTables tables, SoundFileLookup sounds) : ITableUnit
    {
        private const float CentimetersPerMeter = 100f;

        private static readonly SceneEventCursor[] Cursors =
        [
            SceneEventCursor.Normal, SceneEventCursor.Active, SceneEventCursor.Drag, SceneEventCursor.Drag,
            SceneEventCursor.Vertical, SceneEventCursor.Drag, SceneEventCursor.Wait, SceneEventCursor.Attack,
            SceneEventCursor.Skill, SceneEventCursor.Land, SceneEventCursor.Board, SceneEventCursor.Forbid,
            SceneEventCursor.Active, SceneEventCursor.Pick, SceneEventCursor.Camera, SceneEventCursor.Chat,
            SceneEventCursor.Player, SceneEventCursor.Click, SceneEventCursor.Hide, SceneEventCursor.Search,
            SceneEventCursor.Block, SceneEventCursor.Repair, SceneEventCursor.Feed,
        ];

        public string Name => "scene-events";

        public string Path => SceneEventTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.SceneEvents?.Select(Entry);
        }

        private SceneEventEntry Entry(ObjectEventRecord row)
        {
            return new SceneEventEntry
            {
                Id = row.Id,
                Name = row.Name,
                Kind = (SceneEventKind)row.EventType,
                Trigger = (SceneEventTrigger)row.ArouseType,
                TriggerRadius = row.ArouseRadius / CentimetersPerMeter,
                EffectId = ToOptionalId(row.Effect),
                SoundPath = sounds.Find(row.Music, $"objevent {row.Id}", "the scene event has no sound"),
                BornEffectId = ToOptionalId(row.BornEffect),
                Cursor = row.Cursor >= 0 && row.Cursor < Cursors.Length ? Cursors[row.Cursor] : SceneEventCursor.Normal,
                UsableBy = (SceneEventUser)row.MainCharacterType,
            };
        }

        private static int? ToOptionalId(int id)
        {
            return id > 0 ? id : null;
        }
    }
}
