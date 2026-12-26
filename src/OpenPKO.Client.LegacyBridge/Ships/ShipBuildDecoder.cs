using System;
using Top.Client.Messages;
using Top.Client.Messages.Ships.Data;
using Top.Client.Messages.Ships.Events;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;
using ShipInfoPacket = Top.Legacy.Protocol.Messages.Boats.BoatInfo;

namespace Top.Client.LegacyBridge.Ships
{
    public static class ShipBuildDecoder
    {
        public static IServerEvent DecodeStarted(PacketReader packet)
        {
            return new ShipBuildStartedEvent(Read(packet));
        }

        public static IServerEvent DecodeChanged(PacketReader packet)
        {
            return new ShipBuildChangedEvent(Read(packet));
        }

        private static ShipBuild Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var info = ShipInfoPacket.Read(packet);
            var stats = info.Stats;

            return new ShipBuild(info.ShipName, info.Body.Name, info.IsUpgradable ? ToPart(info.Header) : null,
                info.IsUpgradable ? ToPart(info.Engine) : null, ToPart(info.Cannon), ToPart(info.Equipment),
                new ShipBuildStats(stats.Money, stats.MinAttack, stats.MaxAttack, stats.MaxEndure, stats.Speed,
                    stats.Distance, stats.Defence, stats.MaxSupply, stats.Consume, stats.AttackTime, stats.Capacity));
        }

        private static ShipBuildPart ToPart(BoatInfoPart part)
        {
            return new ShipBuildPart(part.Flag, part.Name);
        }
    }
}
