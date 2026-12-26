using Godot;

namespace OpenPKO.Client.UI;

public partial class CooldownFill : Panel
{
    private float _cooldownLeft;

    public void SetCooldown(float cooldownLeft)
    {
        if (cooldownLeft == _cooldownLeft)
        {
            return;
        }

        _cooldownLeft = cooldownLeft;

        var inset = -OffsetBottom;

        Visible = cooldownLeft > 0f;
        OffsetTop = -inset - ((GetParentControl().Size.Y - (2f * inset)) * cooldownLeft);
    }
}
