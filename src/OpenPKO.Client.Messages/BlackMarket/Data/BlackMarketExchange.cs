namespace OpenPKO.Client.Messages.BlackMarket.Data
{
    public record BlackMarketExchange(int GiveItemId, int GiveCount, int ReceiveItemId, int ReceiveCount,
        int TimeValue);
}
