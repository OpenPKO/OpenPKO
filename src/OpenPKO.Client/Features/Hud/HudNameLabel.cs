using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class HudNameLabel : Label
{
    private HudFrameKind _kind;

    private bool _isDead;

    [Export]
    public HudFrameKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;

            ApplyStyle();
        }
    }

    public bool IsDead
    {
        get => _isDead;
        set
        {
            _isDead = value;

            ApplyStyle();
        }
    }

    public override void _Ready()
    {
        ApplyStyle();
    }

    private void ApplyStyle()
    {
        ThemeTypeVariation = HudTextStyle.NameOf(Kind, IsDead);
    }
}
