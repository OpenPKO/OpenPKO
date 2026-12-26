using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Craft;

public abstract partial class CraftGame : Control
{
    protected const string IdleText = "—";

    private const double RollSeconds = 0.05;

    private bool _isRolling;

    private double _sinceRoll;

    public virtual bool HasRunBar => false;

    public virtual void Setup(Localizer localizer)
    {
    }

    public abstract void Reset();

    public abstract void StartRun(CraftSession session);

    public virtual void Animate(double delta, CraftSession session)
    {
        if (!_isRolling)
        {
            return;
        }

        _sinceRoll += delta;

        if (_sinceRoll < RollSeconds)
        {
            return;
        }

        _sinceRoll %= RollSeconds;

        Roll();
    }

    public virtual void ShowResult(CraftResult result)
    {
    }

    protected void StartRolling()
    {
        _isRolling = true;
        _sinceRoll = 0;

        Roll();
    }

    protected void StopRolling()
    {
        _isRolling = false;
    }

    protected virtual void Roll()
    {
    }
}
