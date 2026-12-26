using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Forge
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
