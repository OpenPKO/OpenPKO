using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.LegacyBridge.Forge
{
    public static class ForgeKindMapper
    {
        private static readonly IReadOnlyDictionary<ForgeKind, byte> ForgeTypesByKind =
            new Dictionary<ForgeKind, byte>
            {
                [ForgeKind.Forge] = 1,
                [ForgeKind.Combine] = 2,
                [ForgeKind.Socket] = 3,
                [ForgeKind.Effectiveness] = 5,
                [ForgeKind.EquipmentUpgrade] = 7,
                [ForgeKind.GemExtraction] = 9,
            };

        private static readonly IReadOnlyDictionary<byte, ForgeKind> KindsByForgeType =
            ForgeTypesByKind.ToDictionary(pair => pair.Value, pair => pair.Key);

        public static byte ToForgeType(ForgeKind kind)
        {
            return ForgeTypesByKind[kind];
        }

        public static ForgeKind? ToKind(byte forgeType)
        {
            return KindsByForgeType.TryGetValue(forgeType, out var kind) ? kind : null;
        }
    }
}
