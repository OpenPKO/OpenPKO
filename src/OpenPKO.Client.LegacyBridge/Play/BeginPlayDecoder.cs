using System;
using OpenPKO.Client.Messages;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class BeginPlayDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return BeginPlayFailedEventMapper.ToBeginPlayFailedEvent(BeginPlayReply.Read(packet).Code);
        }
    }
}
