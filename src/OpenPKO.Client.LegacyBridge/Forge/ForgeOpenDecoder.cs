using System;
using Top.Client.Messages;
using Top.Client.Messages.Forge.Data;
using Top.Client.Messages.Forge.Events;
using Top.Legacy.Protocol.Messages.Forge;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Forge
{
    public static class ForgeOpenDecoder
    {
        public static Func<PacketReader, IServerEvent> For(ForgeKind kind)
        {
            return packet =>
            {
                BeginForgeNotice.Read(packet);

                return new ForgeOpenedEvent(kind);
            };
        }
    }
}
