using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class AttributeReassignRequest
    {
        public AttributeReassignRequest(IReadOnlyList<CharacterAttribute> attributes)
        {
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
        }

        public IReadOnlyList<CharacterAttribute> Attributes { get; }

        public static AttributeReassignRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var attributes = new CharacterAttribute[packet.ReadByte()];

            for (var i = 0; i < attributes.Length; i++)
            {
                var id = packet.ReadShort();

                if (id is < byte.MinValue or > byte.MaxValue)
                {
                    throw new InvalidDataException($"An attribute reassign names the attribute id {id}.");
                }

                attributes[i] = new CharacterAttribute((byte)id, packet.ReadInt());
            }

            return new AttributeReassignRequest(attributes);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(checked((byte)Attributes.Count));

            foreach (var attribute in Attributes)
            {
                packet.WriteShort(attribute.Id);
                packet.WriteInt(checked((int)attribute.Value));
            }
        }
    }
}
