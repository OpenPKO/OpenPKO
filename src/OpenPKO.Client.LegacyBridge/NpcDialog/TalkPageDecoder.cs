using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
{
    public static class TalkPageDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = TalkPage.Read(packet);

            return new NpcDialogPageShownEvent(page.NpcId, page.Command, page.Text, Array.Empty<string>(),
                Array.Empty<NpcDialogQuest>());
        }
    }
}
