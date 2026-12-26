using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.LegacyBridge.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class EnterMapDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var reply = EnterMapReply.Read(packet);

            if (reply.IsRefused)
            {
                return BeginPlayFailedEventMapper.ToBeginPlayFailedEvent(reply.Code);
            }

            return new MapEnteredEvent(reply.SwitchMap.MapName, (EnterType)reply.SwitchMap.EnterType,
                CharacterStateMapper.ToCharacterState(reply.Actor, reply.Attributes),
                BagSyncMapper.ToBagSync(reply.Kitbag), reply.IsKitbagLocked,
                EquipmentMapper.ToEquipment(reply.Actor.Look),
                reply.Boats.Select(ship => CharacterStateMapper.ToCharacterState(ship.Actor, ship.Attributes)).ToArray(),
                reply.MainCharacterId, ToShipCargo(reply))
            {
                SkillBag = SkillBagMapper.ToSkillBagChangedEvent(reply.Actor.WorldId, reply.SkillBagType,
                    reply.DefaultSkillId, reply.SkillBag),
                CanParty = reply.SwitchMap.CanTeam,
                HotbarSlots = reply.Shortcuts.Select(slot => new HotbarSlot((HotbarSlotType)slot.Type, slot.GridId))
                    .ToArray(),
                SkillStates = SkillStateMapper.ToSkillStates(reply.ServerTime, reply.SkillStates),
                ShipSkillStates = ToShipSkillStates(reply),
            };
        }

        private static IReadOnlyDictionary<uint, BagSync> ToShipCargo(EnterMapReply reply)
        {
            var cargo = new Dictionary<uint, BagSync>();

            foreach (var ship in reply.Boats)
            {
                cargo[ship.Actor.WorldId] = BagSyncMapper.ToBagSync(ship.Kitbag);
            }

            return cargo;
        }

        private static IReadOnlyDictionary<uint, IReadOnlyList<CharacterSkillState>> ToShipSkillStates(
            EnterMapReply reply)
        {
            var states = new Dictionary<uint, IReadOnlyList<CharacterSkillState>>();

            foreach (var ship in reply.Boats)
            {
                states[ship.Actor.WorldId] = SkillStateMapper.ToSkillStates(ship.ServerTime, ship.SkillStates);
            }

            return states;
        }
    }
}
