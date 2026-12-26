namespace OpenPKO.Client.Features.Combat;

public class AttackSendGuard(double interval, int maximumSendsWithoutFight, double startTime)
{
    private double _lastSendTime = startTime;

    private int _sendsWithoutFight;

    public bool IsSpent => _sendsWithoutFight >= maximumSendsWithoutFight;

    public bool CanSend(double now)
    {
        return now >= _lastSendTime + interval;
    }

    public void CountSend(double now)
    {
        _lastSendTime = now;
        _sendsWithoutFight++;
    }

    public void CountFight()
    {
        _sendsWithoutFight = 0;
    }
}
