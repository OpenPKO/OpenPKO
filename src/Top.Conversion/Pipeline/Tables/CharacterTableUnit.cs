using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Characters;
using Top.Logging;
using Original = Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps characterinfo rows to character entries, naming the model each one
    /// converts to and the rig entry it animates through, which is its action
    /// set. A player wears its default parts; a monster is one merged model
    /// named after its skeleton. A boat or a tower is built of a part per slot.
    /// A row on a model cut with the action set of another row takes the rig of
    /// that action set, and is reported.
    /// </summary>
    public class CharacterTableUnit(ClientTables tables) : ITableUnit
    {
        public string Name => "characters";

        public string Path => CharacterTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Characters?.Select(Entry);
        }

        private CharacterEntry Entry(Original.CharacterInfoRecord row)
        {
            return new CharacterEntry
            {
                Id = row.Id,
                Name = row.Name,
                Body = CreateBody(row),
                Height = row.Height,
                Radius = row.Radius,
                Territory = row.Territory,
                SeaHeight = row.SeaHeight,
                EffectAction = CreateEffectAction(row.EffectActionIds),
            };
        }

        private BodyEntry CreateBody(Original.CharacterInfoRecord row)
        {
            var rigId = SelectRigId(row);

            return row.ModalType switch
            {
                Original.CharacterModalType.MainCharacter => new PlayerBodyEntry
                {
                    Kind = CharacterKind.Player,
                    RigId = rigId,
                    DefaultItems = ClientTables.SelectDefaultItems(row),
                },
                Original.CharacterModalType.Boat => new PartsBodyEntry
                {
                    Kind = CharacterKind.Boat,
                    RigId = rigId,
                    PartPaths = SelectPartPaths(row),
                },
                Original.CharacterModalType.Employee => new PartsBodyEntry
                {
                    Kind = CharacterKind.Tower,
                    RigId = rigId,
                    PartPaths = SelectPartPaths(row),
                },
                _ => new CreatureBodyEntry
                {
                    Kind = CharacterKind.Creature,
                    RigId = rigId,
                    ModelPath = OutputPaths.ModelContentPath(ContentKind.Character, $"{row.Model:D4}"),
                },
            };
        }

        private int SelectRigId(Original.CharacterInfoRecord row)
        {
            var rigId = tables.SelectRigId(row);

            if (rigId != row.ActionId)
            {
                Log.Warning($"characterinfo {row.Id} '{row.Name}' plays action set {row.ActionId}, " +
                            $"but model {row.Model} is cut with action set {rigId}, so it takes rig {rigId}");
            }

            return rigId;
        }

        private string[] SelectPartPaths(Original.CharacterInfoRecord row)
        {
            return tables.SelectMachineModules(row)
                .Select(module => module == null ? null : OutputPaths.ModelContentPath(ContentKind.Machine, module))
                .ToArray();
        }

        private static EffectAction CreateEffectAction(int[] ids)
        {
            if (ids is not [var keyIndex, > 0 and var effect, ..])
            {
                return null;
            }

            return new EffectAction { KeyIndex = keyIndex, Effect = effect, Dummy = ids.Length > 2 ? ids[2] : 0 };
        }
    }
}
