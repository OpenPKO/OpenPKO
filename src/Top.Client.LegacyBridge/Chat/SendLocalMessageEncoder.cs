using System;
using Top.Client.Messages.Chat.Commands;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class SendLocalMessageEncoder
    {
        internal const string GateDroppedEmoticon = "#21";

        internal const string GateCarriedEmoticon = "#99";

        public static void Encode(SendLocalMessageCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new SayRequest(command.Text.Replace(GateDroppedEmoticon, GateCarriedEmoticon)).Write(packet);
        }
    }
}
