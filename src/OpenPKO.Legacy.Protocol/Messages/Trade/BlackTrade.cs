namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public record BlackTrade(
        ushort GiveItemId,
        ushort GiveCount,
        ushort ReceiveItemId,
        ushort ReceiveCount,
        ushort TimeValue);
}
