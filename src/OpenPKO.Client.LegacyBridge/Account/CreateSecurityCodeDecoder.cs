using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class CreateSecurityCodeDecoder
    {
        private const ushort Created = 0;

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var code = CreateSecondPasswordReply.Read(packet).Code;

            if (code == Created)
            {
                return new SecurityCodeCreatedEvent();
            }

            return new CreateSecurityCodeFailedEvent(ServerError.ToCode(code));
        }
    }
}
