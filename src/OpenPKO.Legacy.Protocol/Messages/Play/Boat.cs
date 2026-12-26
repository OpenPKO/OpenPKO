using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class Boat
    {
        public Boat(ActorCreate actor, byte attributeType, IReadOnlyList<CharacterAttribute> attributes,
            KitbagSync kitbag, uint serverTime, IReadOnlyList<SkillState> skillStates)
        {
            Actor = actor ?? throw new ArgumentNullException(nameof(actor));
            AttributeType = attributeType;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            Kitbag = kitbag ?? throw new ArgumentNullException(nameof(kitbag));
            ServerTime = serverTime;
            SkillStates = skillStates ?? throw new ArgumentNullException(nameof(skillStates));
        }

        public ActorCreate Actor { get; }

        public byte AttributeType { get; }

        public IReadOnlyList<CharacterAttribute> Attributes { get; }

        public KitbagSync Kitbag { get; }

        public uint ServerTime { get; }

        public IReadOnlyList<SkillState> SkillStates { get; }

        public static Boat Read(PacketReader packet, IReadOnlyCollection<short> boatItemIds)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var actor = ActorCreate.Read(packet);
            var attributeType = packet.ReadByte();
            var attributes = CharacterAttribute.ReadList(packet);
            var kitbag = KitbagSync.Read(packet, boatItemIds);
            var serverTime = packet.ReadUInt();

            return new Boat(actor, attributeType, attributes, kitbag, serverTime, SkillState.ReadList(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            Actor.Write(packet);
            packet.WriteByte(AttributeType);
            CharacterAttribute.WriteList(packet, Attributes);
            Kitbag.Write(packet);
            packet.WriteUInt(ServerTime);
            SkillState.WriteList(packet, SkillStates);
        }
    }
}
