using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class LoginDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var reply = LoginReply.Read(packet);

            if (reply.IsRefused)
            {
                return new LoginFailedEvent(ServerError.ToCode(reply.Code));
            }

            return new LoginSucceededEvent(reply.Characters.Select(CharacterSlotMapper.ToCharacterSlot),
                reply.SlotCap, reply.HasSecondPassword);
        }
    }
}
