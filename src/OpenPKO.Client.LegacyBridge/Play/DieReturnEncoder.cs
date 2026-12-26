using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class DieReturnEncoder
    {
        public static void Encode(ChooseRespawnCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new DieReturnRequest((byte)command.Choice).Write(packet);
        }
    }
}
