using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class RequestExperienceRateEncoder
    {
        public static void Encode(RequestExperienceRateCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new RateRequest().Write(packet);
        }
    }
}
