using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Transport
{
    public interface IGateListener
    {
        void OnOpened();

        void OnReceived(ushort opcode, PacketReader packet);

        void OnClosed(CloseReason reason);
    }
}
