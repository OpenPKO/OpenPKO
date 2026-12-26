namespace OpenPKO.Client.Messages.Play.Events
{
    public class BeginPlayFailedEvent : IServerEvent
    {
        public BeginPlayFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
