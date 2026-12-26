using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Ships.Data;
using Top.Client.Messages.Ships.Events;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class BerthListDecoder
    {
        private const string StateTagStart = "  [Status";

        private const string StateTagEnd = "]";

        private static readonly IReadOnlyDictionary<string, DockShipState> StateWords =
            new Dictionary<string, DockShipState>
            {
                ["Good"] = DockShipState.Ready,
                ["Worst"] = DockShipState.Damaged,
                ["Bad"] = DockShipState.LowFuel,
                ["Sunken"] = DockShipState.Sunk,
            };

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var list = BerthList.Read(packet);

            return new DockListShownEvent(list.NpcId, (DockListType)list.ListType,
                list.BoatNames.Select(ToDockShip).ToArray());
        }

        private static DockShip ToDockShip(string text)
        {
            var start = text.LastIndexOf(StateTagStart, StringComparison.Ordinal);
            var wordStart = start + StateTagStart.Length + 1;
            var wordEnd = text.Length - StateTagEnd.Length;

            if (start < 0 || wordStart > wordEnd || !text.EndsWith(StateTagEnd, StringComparison.Ordinal)
                || !StateWords.TryGetValue(text.Substring(wordStart, wordEnd - wordStart), out var state))
            {
                return new DockShip(text, null);
            }

            return new DockShip(text.Substring(0, start), state);
        }
    }
}
