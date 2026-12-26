using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class FightAskEncoder
    {
        public static void Encode(FightAskCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TeamFightAskRequest((byte)command.Kind, command.TargetWorldId, unchecked((uint)command.TargetHandle))
                .Write(packet);
        }
    }
}
