namespace OpenPKO.Legacy.Protocol.Transport
{
    public enum CloseReason
    {
        CallerClosed,
        Unreachable,
        HandshakeFailed,
        GateClosed,
        TimedOut,
        Broken,
    }
}
