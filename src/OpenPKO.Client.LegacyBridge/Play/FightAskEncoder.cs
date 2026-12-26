using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
