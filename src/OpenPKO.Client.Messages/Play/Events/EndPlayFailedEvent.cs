namespace OpenPKO.Client.Messages.Play.Events
{
    public class EndPlayFailedEvent : IServerEvent
    {
        public EndPlayFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
