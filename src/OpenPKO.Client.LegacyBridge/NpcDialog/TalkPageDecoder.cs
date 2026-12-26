using System;
using Top.Client.Messages;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.Messages.NpcDialog.Events;
using Top.Legacy.Protocol.Messages.Talk;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcDialog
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
