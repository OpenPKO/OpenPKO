using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class BeginPlayFailedEventMapper
    {
        public static BeginPlayFailedEvent ToBeginPlayFailedEvent(ushort code)
        {
            return new BeginPlayFailedEvent(ServerError.ToCode(code));
        }
    }
}
