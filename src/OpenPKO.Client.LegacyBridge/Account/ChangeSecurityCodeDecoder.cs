using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class ChangeSecurityCodeDecoder
    {
        private const ushort Changed = 0;

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var code = ChangeSecondPasswordReply.Read(packet).Code;

            if (code == Changed)
            {
                return new SecurityCodeChangedEvent();
            }

            return new ChangeSecurityCodeFailedEvent(ServerError.ToCode(code));
        }
    }
}
