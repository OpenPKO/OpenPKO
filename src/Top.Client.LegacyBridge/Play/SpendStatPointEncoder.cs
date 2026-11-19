using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Characters;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
