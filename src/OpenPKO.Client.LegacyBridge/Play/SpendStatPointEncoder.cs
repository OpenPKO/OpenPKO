using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class SpendStatPointEncoder
    {
        private const int OnePoint = 1;

        public static void Encode(SpendStatPointCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var id = (byte)(CharacterAttribute.Strength + (int)command.Stat);

            new AttributeReassignRequest([new CharacterAttribute(id, OnePoint)]).Write(packet);
        }
    }
}
