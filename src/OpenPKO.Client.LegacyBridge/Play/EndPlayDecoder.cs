using System;
using System.Linq;
using OpenPKO.Client.LegacyBridge.Account;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class EndPlayDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var reply = EndPlayReply.Read(packet);

            if (reply.IsRefused)
            {
                return new EndPlayFailedEvent(ServerError.ToCode(reply.Code));
            }

            return new PlayEndedEvent(reply.Characters.Select(CharacterSlotMapper.ToCharacterSlot),
                reply.SlotCap);
        }
    }
}
