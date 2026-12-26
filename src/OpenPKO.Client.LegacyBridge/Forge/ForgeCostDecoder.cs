using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Forge
{
    public static class ForgeCostDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            var notice = ItemForgeAskNotice.Read(packet);

            return ForgeKindMapper.ToKind(notice.Type) is { } kind
                ? new ForgeCostAskedEvent(kind, notice.Gold)
                : null;
        }
    }
}
