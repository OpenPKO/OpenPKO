namespace OpenPKO.Client.Messages.Account.Events
{
    public class ChangeSecurityCodeFailedEvent : IServerEvent
    {
        public ChangeSecurityCodeFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
