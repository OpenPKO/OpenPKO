using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class DeleteCharacterDecoder
    {
        private const ushort Deleted = 0;

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var code = DeleteCharacterReply.Read(packet).Code;

            if (code == Deleted)
            {
                return new CharacterDeletedEvent();
            }

            return new DeleteCharacterFailedEvent(ServerError.ToCode(code));
        }
    }
}
