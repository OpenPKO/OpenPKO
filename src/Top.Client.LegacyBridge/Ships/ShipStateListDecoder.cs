using System;
using Top.Client.LegacyBridge.Play;
using Top.Client.Messages;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class ShipStateListDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var ship = AddItemCharacterNotice.Read(packet).Boat;

            return new SkillStatesChangedEvent(ship.Actor.WorldId,
                SkillStateMapper.ToSkillStates(ship.ServerTime, ship.SkillStates));
        }
    }
}
