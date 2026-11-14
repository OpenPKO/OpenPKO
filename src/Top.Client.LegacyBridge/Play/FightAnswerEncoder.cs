using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class FightAnswerEncoder
    {
        public static void Encode(FightAnswerCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TeamFightAnswerRequest(command.IsAccepted).Write(packet);
        }
    }
}
