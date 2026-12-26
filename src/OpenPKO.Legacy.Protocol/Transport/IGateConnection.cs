using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Transport
{
    public interface IGateConnection : IDisposable
    {
        void Open(IGateListener listener);

        void Send(ushort opcode, Action<PacketWriter> payload);
    }
}
