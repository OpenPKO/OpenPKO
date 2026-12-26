using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class CreateCharacterDecoder
    {
        private const ushort Created = 0;

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var code = CreateCharacterReply.Read(packet).Code;

            if (code == Created)
            {
                return new CharacterCreatedEvent();
            }

            return new CreateCharacterFailedEvent(ServerError.ToCode(code));
        }
    }
}
