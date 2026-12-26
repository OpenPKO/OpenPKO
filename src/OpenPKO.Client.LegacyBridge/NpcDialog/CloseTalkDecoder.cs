using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
{
    public static class CloseTalkDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new NpcDialogClosedEvent(CloseTalk.Read(packet).NpcId);
        }
    }
}
