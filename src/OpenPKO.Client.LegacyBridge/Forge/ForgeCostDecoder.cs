using Top.Client.Messages;
using Top.Client.Messages.Forge.Events;
using Top.Legacy.Protocol.Messages.Forge;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Forge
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
