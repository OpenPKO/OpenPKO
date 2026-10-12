namespace Top.Client.Messages.Account.Events
{
    public class CreateSecurityCodeFailedEvent : IServerEvent
    {
        public CreateSecurityCodeFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
