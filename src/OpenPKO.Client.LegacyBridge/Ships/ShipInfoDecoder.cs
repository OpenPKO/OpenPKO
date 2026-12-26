using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Ships.Events;
using OpenPKO.Legacy.Protocol.Packets;
using ShipInfoPacket = OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo;

namespace OpenPKO.Client.LegacyBridge.Ships
{
    public static class ShipInfoDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var info = ShipInfoPacket.Read(packet);
            var stats = info.Stats;

            return new ShipInfoReceivedEvent(new ShipInfo(info.BoatId, info.Name, info.ShipName,
                stats.MinAttack, stats.MaxAttack, stats.Speed, stats.Distance, stats.Defence, stats.AttackTime,
                stats.Capacity));
        }
    }
}
