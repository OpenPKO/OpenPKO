using System;
using Top.Client.Messages;
using Top.Client.Messages.Boats.Data;
using Top.Client.Messages.Boats.Events;
using Top.Legacy.Protocol.Packets;
using BoatInfoPacket = Top.Legacy.Protocol.Messages.Boats.BoatInfo;

namespace Top.Client.LegacyBridge.Boats
{
    public static class BoatInfoDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var info = BoatInfoPacket.Read(packet);
            var stats = info.Stats;

            return new BoatInfoReceivedEvent(new BoatInfo(info.BoatId, info.Name, info.ShipName,
                stats.MinAttack, stats.MaxAttack, stats.Speed, stats.Distance, stats.Defence, stats.AttackTime,
                stats.Capacity));
        }
    }
}
