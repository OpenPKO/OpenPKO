using System;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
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
