using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class CharacterEffectNotice
    {
        public CharacterEffectNotice(uint worldId, int effectId)
        {
            WorldId = worldId;
            EffectId = effectId;
        }

        public uint WorldId { get; }

        public int EffectId { get; }

        public static CharacterEffectNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();

            return new CharacterEffectNotice(worldId, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteInt(EffectId);
        }
    }
}
