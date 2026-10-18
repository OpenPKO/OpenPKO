using System;
using System.Collections.Generic;
using Top.Legacy.Protocol.Messages.Characters;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Play
{
    public class FightResult
    {
        public const short DeadState = 0x0100;

        public FightResult(short fightState, byte attributeType, IReadOnlyList<CharacterAttribute> attributes,
            SkillStateSync skillStates)
        {
            FightState = fightState;
            AttributeType = attributeType;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            SkillStates = skillStates;
        }

        public short FightState { get; }

        public byte AttributeType { get; }

        public IReadOnlyList<CharacterAttribute> Attributes { get; }

        public SkillStateSync SkillStates { get; }

        public bool IsDead => (FightState & DeadState) != 0;

        public static FightResult ReadAfterState(short fightState, PacketReader packet)
        {
            var attributeType = packet.ReadByte();
            var attributes = CharacterAttribute.ReadList(packet);

            return new FightResult(fightState, attributeType, attributes, SkillStateSync.ReadOptional(packet));
        }

        public void WriteAfterState(PacketWriter packet)
        {
            packet.WriteByte(AttributeType);
            CharacterAttribute.WriteList(packet, Attributes);
            SkillStateSync.WriteOptional(packet, SkillStates);
        }
    }
}
