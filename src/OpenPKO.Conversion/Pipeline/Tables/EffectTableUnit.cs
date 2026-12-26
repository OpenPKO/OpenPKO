using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// The original chooses the effect kind and the loop rule by id range, with the ranges of its first create. The
    /// entry holds the results. A row that names no particle effect file, or a follow rule that the original does not
    /// have, is logged and does not emit.
    /// </summary>
    public class EffectTableUnit(ClientTables tables, SourcePaths source) : ITableUnit
    {
        private const string ParticleEffectExtension = ".par";

        private const float CentimetresPerMetre = 100f;

        private const int SceneEffectType = 0;

        private const int LastEffectType = 5;

        private const int OneShotPlayTime = 1;

        private const int FirstCharacterId = 400;

        private static readonly FollowMode[] FollowModes = [FollowMode.Bind, FollowMode.Follow, FollowMode.FollowDirection];

        /// <summary>
        /// The attached effects that the original shows only while the character runs (CHA_EFFECT1 to CHA_EFFECT4).
        /// </summary>
        public static readonly int[] RunningEffectIds = [452, 453, 459, 468];

        private HashSet<string> _particleEffectFiles;

        public string Name => "effects";

        public string Path => EffectTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Effects?.Select(Entry).Where(entry => entry != null);
        }

        private EffectEntry Entry(SceneEffectInfoRecord row)
        {
            var context = $"sceneffectinfo {row.Id}";

            if (!TryFindFollowMode(row, out var follow))
            {
                Log.Warning($"{context}: effect type {row.EffectType} and object type {row.ObjectType} "
                            + "name no follow rule, skipped");

                return null;
            }

            if (!row.Name.EndsWith(ParticleEffectExtension, StringComparison.OrdinalIgnoreCase)
                || !IsParticleEffectFile(row.Name))
            {
                Log.Warning($"{context}: '{row.Name}' names no particle effect, skipped");

                return null;
            }

            return new EffectEntry
            {
                Id = row.Id,
                ParticleEffect = System.IO.Path.GetFileNameWithoutExtension(row.Name).ToLowerInvariant(),
                DisplayName = string.IsNullOrEmpty(row.DisplayName) ? null : row.DisplayName,
                Kind = FindKind(row.Id),
                Dummies = row.DummyIds,
                SecondDummy = row.Dummy2,
                Follow = follow,
                HeightOffset = row.HeightOffset / CentimetresPerMetre,
                PlayTime = row.PlayTime,
                Loops = FindKind(row.Id) != EffectKind.OneShot || (int)row.PlayTime != OneShotPlayTime,
                RepeatsUntilPlayTime = RepeatsUntilPlayTime(row.Id),
                ShowsWhileRunning = RunningEffectIds.Contains(row.Id),
                LightId = row.LightId,
                BaseSize = row.BaseSize,
            };
        }

        private static bool TryFindFollowMode(SceneEffectInfoRecord row, out FollowMode follow)
        {
            follow = FollowMode.None;

            if (row.EffectType == SceneEffectType)
            {
                return true;
            }

            if (row.EffectType is < SceneEffectType or > LastEffectType
                || row.ObjectType < 0 || row.ObjectType >= FollowModes.Length)
            {
                return false;
            }

            follow = FollowModes[row.ObjectType];

            return true;
        }

        private static bool RepeatsUntilPlayTime(int id)
        {
            return id is >= 809 and <= 818;
        }

        private static EffectKind FindKind(int id)
        {
            if (id is (>= 100 and < 400) or (>= 800 and < 1000) or (>= 564 and < 600))
            {
                return EffectKind.OneShot;
            }

            return id < FirstCharacterId ? EffectKind.Scene : EffectKind.Character;
        }

        private bool IsParticleEffectFile(string fileName)
        {
            _particleEffectFiles ??= Directory.Exists(source.Effects)
                ? new HashSet<string>(Directory.GetFiles(source.Effects).Select(System.IO.Path.GetFileName),
                    StringComparer.OrdinalIgnoreCase)
                : [];

            return _particleEffectFiles.Contains(fileName);
        }
    }
}
