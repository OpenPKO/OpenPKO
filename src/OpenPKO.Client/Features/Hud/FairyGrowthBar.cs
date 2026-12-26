using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class FairyGrowthBar : HudBar
{
    private bool _isFull;

    public bool IsFull
    {
        get => _isFull;
        set
        {
            _isFull = value;

            ApplyStyle();
        }
    }

    public override void _Ready()
    {
        base._Ready();

        ApplyStyle();
    }

    private void ApplyStyle()
    {
        ThemeTypeVariation = IsFull ? HudBarStyle.FairyGrowthBarFullGrowth : HudBarStyle.FairyGrowthBar;
    }
}
