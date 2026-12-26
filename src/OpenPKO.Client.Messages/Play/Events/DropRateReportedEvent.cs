namespace OpenPKO.Client.Messages.Play.Events
{
    public class DropRateReportedEvent : IServerEvent
    {
        public DropRateReportedEvent(float rate)
        {
            Rate = rate;
        }

        public float Rate { get; }
    }
}
