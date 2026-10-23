using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Boats.Data;
using Top.Client.Messages.Boats.Events;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Boats
{
    public static class BerthListDecoder
    {
        private const string StateTagStart = "  [Status";

        private const string StateTagEnd = "]";

        private static readonly IReadOnlyDictionary<string, DockBoatState> StateWords =
            new Dictionary<string, DockBoatState>
            {
                ["Good"] = DockBoatState.Ready,
                ["Worst"] = DockBoatState.Damaged,
                ["Bad"] = DockBoatState.LowFuel,
                ["Sunken"] = DockBoatState.Sunk,
            };

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var list = BerthList.Read(packet);

            return new DockListShownEvent(list.NpcId, (DockListType)list.ListType,
                list.BoatNames.Select(ToDockBoat).ToArray());
        }

        private static DockBoat ToDockBoat(string text)
        {
            var start = text.LastIndexOf(StateTagStart, StringComparison.Ordinal);
            var wordStart = start + StateTagStart.Length + 1;
            var wordEnd = text.Length - StateTagEnd.Length;

            if (start < 0 || wordStart > wordEnd || !text.EndsWith(StateTagEnd, StringComparison.Ordinal)
                || !StateWords.TryGetValue(text.Substring(wordStart, wordEnd - wordStart), out var state))
            {
                return new DockBoat(text, null);
            }

            return new DockBoat(text.Substring(0, start), state);
        }
    }
}
