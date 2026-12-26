namespace Top.Client.Messages.Account.Events
{
    public class DeleteCharacterFailedEvent : IServerEvent
    {
        public DeleteCharacterFailedEvent(ServerErrorCode code)
        {
            Code = code;
        }

        public ServerErrorCode Code { get; }
    }
}
