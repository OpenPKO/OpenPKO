using System;
using Top.Client.Messages;
using Top.Client.Messages.Ships.Data;
using Top.Client.Messages.Ships.Events;
using Top.Legacy.Protocol.Packets;
using ShipInfoPacket = Top.Legacy.Protocol.Messages.Boats.BoatInfo;

namespace Top.Client.LegacyBridge.Ships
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
