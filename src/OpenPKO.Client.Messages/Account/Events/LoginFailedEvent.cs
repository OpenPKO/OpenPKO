namespace OpenPKO.Client.Messages.Account.Events
{
    public class LoginFailedEvent : IServerEvent
    {
        public LoginFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
