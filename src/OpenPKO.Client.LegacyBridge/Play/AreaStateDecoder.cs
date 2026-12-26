using System;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class AreaStateDecoder
    {
        private const float CellSize = 2f;

        public static IServerEvent DecodeCellStates(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var seen = AreaStateBeginSee.Read(packet);

            return new AreaStatesChangedEvent(ToCellCorner(seen.CellX, seen.CellY),
                seen.States.Where(state => !state.IsPlaceholder).Select(state => (int)state.Id).ToArray());
        }

        public static IServerEvent DecodeCellOutOfSight(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var gone = AreaStateEndSee.Read(packet);

            return new AreaStatesChangedEvent(ToCellCorner(gone.CellX, gone.CellY), []);
        }

        private static Vector2 ToCellCorner(short cellX, short cellY)
        {
            return new Vector2(cellX * CellSize, cellY * CellSize);
        }
    }
}
