using System;
using OpenPKO.Client.LegacyBridge.Play;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Ships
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
