namespace OpenPKO.Client.Messages.Play.Events
{
    public class ExperienceRateReportedEvent : IServerEvent
    {
        public ExperienceRateReportedEvent(float rate)
        {
            Rate = rate;
        }

        public float Rate { get; }
    }
}
