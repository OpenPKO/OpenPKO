using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps sceneobjinfo rows to scene-object entries.
    /// </summary>
    public class SceneObjectTableUnit(ClientTables tables, SourcePaths source) : ITableUnit
    {
        private const float CentimetresPerMetre = 100f;

        private const uint PostureHelperId = 0;

        private const string ChairHelperName = "chair";

        private const string WallHelperName = "wall";

        public string Name => "scene-objects";

        public string Path => SceneObjectTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.SceneObjects?.Select(Entry);
        }

        private PointLightKey[] SelectAnimation(int animationId)
        {
            if (tables.LightAnimations is not { } animations || animationId < 0
                || animationId >= animations.Groups.Count || animations.Groups[animationId].Keyframes.Count == 0)
            {
                return null;
            }

            return animations.Groups[animationId].Keyframes
                .Select(key => new PointLightKey
                {
                    Frame = key.Id,
                    Color = new Rgb(ToByte(key.Ambient[0]), ToByte(key.Ambient[1]), ToByte(key.Ambient[2])),
                    Range = key.Range,
                })
                .ToArray();
        }

        private static byte ToByte(float channel)
        {
            return (byte)System.Math.Round(channel * byte.MaxValue);
        }

        private PostureEntry ReadPosture(SceneObjectInfoRecord row)
        {
            var context = $"sceneobjinfo {row.Id}";
            var path = source.Model("scene", row.Name ?? string.Empty);

            if (!File.Exists(path))
            {
                Log.Warning($"{context}: no model file '{path}', the posture object is left out");

                return null;
            }

            SceneModel model;

            try
            {
                using var stream = File.OpenRead(path);

                model = LmoFile.Read(stream).Model;
            }
            catch (ParseException exception)
            {
                Log.Warning($"{context}: '{path}' does not parse, the posture object is left out: {exception.Message}");

                return null;
            }

            foreach (var geometry in model.GeometryObjects)
            {
                if (FindPostureHelper(geometry.Helper) is { } helper)
                {
                    return CreatePostureEntry(helper.Posture, helper.Matrix * geometry.LocalMatrix);
                }
            }

            Log.Warning($"{context}: '{path}' has no '{ChairHelperName}' box and no '{WallHelperName}' mesh, "
                        + "the posture object is left out");

            return null;
        }

        private static PostureHelper FindPostureHelper(Helper helper)
        {
            if (helper?.Boxes?.FirstOrDefault(box => box.Id == PostureHelperId) is { Name: ChairHelperName } chair)
            {
                return new PostureHelper(PostureKind.Sit, chair.Matrix);
            }

            return helper?.Meshes?.FirstOrDefault(mesh => mesh.Id == PostureHelperId) is { Name: WallHelperName } wall
                ? new PostureHelper(PostureKind.Lean, wall.Matrix)
                : null;
        }

        private static PostureEntry CreatePostureEntry(PostureKind posture, Matrix4x4 anchor)
        {
            return new PostureEntry
            {
                Posture = posture,
                Anchor = new Float3(anchor.M41, anchor.M42, anchor.M43),
                Yaw = (float)(Math.Atan2(anchor.M22, anchor.M21) * (180.0 / Math.PI)),
            };
        }

        private SceneObjectEntry Entry(SceneObjectInfoRecord row)
        {
            var kind = (SceneObjectKind)row.Type;

            SceneObjectEntry entry = kind switch
            {
                SceneObjectKind.Model when row.FadeObjSeq.Length > 0 => new FadeEntry
                {
                    Fade = new SceneObjectFade
                    {
                        MeshIndices = FadeMeshIndices(row.FadeObjSeq), MinOpacity = row.FadeCoefficient,
                    },
                },
                SceneObjectKind.PointLight => new PointLightEntry
                {
                    Color = TableColor.Read(row.PointColor),
                    Range = row.PointLightRange,
                    Attenuation = row.PointLightAttenuation,
                    AnimationId = row.PointLightAnimCtrlId,
                    Animation = SelectAnimation(row.PointLightAnimCtrlId),
                },
                SceneObjectKind.AmbientLight => new AmbientLightEntry { Color = TableColor.Read(row.EnvColor) },
                SceneObjectKind.Fog => new FogEntry { Color = TableColor.Read(row.FogColor) },
                SceneObjectKind.Sound => new SoundEntry
                {
                    SoundPath = row.EnvSound, MaxDistance = row.EnvSoundDistance / CentimetresPerMetre,
                },
                SceneObjectKind.Posture => ReadPosture(row) ?? new SceneObjectEntry(),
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

        // Rows 430, 515, 517, 519 and 520 keep only the count, and the legacy reader fills the IDs with 0. In their models
        // primitives 0 to count - 1 are the roof block, so the count names the first meshes.
        private static int[] FadeMeshIndices(int[] ids)
        {
            return ids.All(id => id == 0) ? Enumerable.Range(0, ids.Length).ToArray() : ids;
        }

        private record PostureHelper(PostureKind Posture, Matrix4x4 Matrix);
    }
}
