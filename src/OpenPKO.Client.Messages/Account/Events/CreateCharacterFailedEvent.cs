namespace OpenPKO.Client.Messages.Account.Events
{
    public class CreateCharacterFailedEvent : IServerEvent
    {
        public CreateCharacterFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
