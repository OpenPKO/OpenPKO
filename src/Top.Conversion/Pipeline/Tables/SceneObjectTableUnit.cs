using System.Collections.Generic;
using System.Linq;
using Top.Contracts.Tables;
using Top.Contracts.Tables.World;
using Top.Legacy.Tables.Records;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps sceneobjinfo rows to scene-object entries.
    /// </summary>
    public class SceneObjectTableUnit(ClientTables tables) : ITableUnit
    {
        private const float CentimetresPerMetre = 100f;

        public string Name => "scene-objects";

        public string Path => SceneObjectTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.SceneObjects?.Select(Entry);
        }

        private static SceneObjectEntry Entry(SceneObjectInfoRecord row)
        {
            var kind = (SceneObjectKind)row.Type;

            SceneObjectEntry entry = kind switch
            {
                SceneObjectKind.Model when row.FadeObjSeq.Length > 0 => new FadeEntry
                {
                    Fade = new SceneObjectFade { MeshIndices = row.FadeObjSeq, MinOpacity = row.FadeCoefficient },
                },
                SceneObjectKind.PointLight => new PointLightEntry
                {
                    Color = TableColor.Read(row.PointColor),
                    Range = row.PointLightRange,
                    Attenuation = row.PointLightAttenuation,
                    AnimationId = row.PointLightAnimCtrlId,
                },
                SceneObjectKind.AmbientLight => new AmbientLightEntry { Color = TableColor.Read(row.EnvColor) },
                SceneObjectKind.Fog => new FogEntry { Color = TableColor.Read(row.FogColor) },
                SceneObjectKind.Sound => new SoundEntry
                {
                    SoundPath = row.EnvSound, MaxDistance = row.EnvSoundDistance / CentimetresPerMetre,
                },
                _ => new SceneObjectEntry(),
            };

            entry.Id = row.Id;
            entry.ModelPath = !string.IsNullOrEmpty(row.Name)
                ? OutputPaths.ModelContentPath(ContentKind.Scene, System.IO.Path.GetFileNameWithoutExtension(row.Name))
                : null;
            entry.DisplayName = string.IsNullOrEmpty(row.DisplayName) ? null : row.DisplayName;
            entry.Kind = kind;
            entry.EnableDirectionalLight = row.EnableEnvLight;
            entry.EnablePointLights = row.EnablePointLight;
            entry.EditorCategory = row.Style;
            entry.Flag = row.Flag;
            entry.UsesAreaAmbientColor = row.SizeFlag != 0;
            entry.UsesTerrainColor = row.ShadeFlag;

            return entry;
        }
    }
}
