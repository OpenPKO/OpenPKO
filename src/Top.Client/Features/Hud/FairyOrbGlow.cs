using Godot;

namespace Top.Client.Features.Hud;

public partial class FairyOrbGlow : Panel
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
        ApplyStyle();
    }

    private void ApplyStyle()
    {
        ThemeTypeVariation = IsFull ? FairyOrbStyle.GlowFullGrowth : FairyOrbStyle.Glow;
    }
}
