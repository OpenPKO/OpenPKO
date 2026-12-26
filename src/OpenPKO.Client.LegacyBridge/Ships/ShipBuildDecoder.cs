using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Ships.Events;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;
using ShipInfoPacket = OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo;

namespace OpenPKO.Client.LegacyBridge.Ships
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
