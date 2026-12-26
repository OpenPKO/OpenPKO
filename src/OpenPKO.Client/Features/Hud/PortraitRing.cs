using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class PortraitRing : Control
{
    private HudFrameKind _kind;

    private PortraitRingState _state;

    [Export] public Panel Halo { get; set; } = null!;

    [Export] public Panel Disc { get; set; } = null!;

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

    public PortraitRingState State
    {
        get => _state;
        set
        {
            _state = value;

            ApplyStyle();
        }
    }

    public override void _Ready()
    {
        ApplyStyle();
    }

    private void ApplyStyle()
    {
        if (Halo == null || Disc == null)
        {
            return;
        }

        Halo.ThemeTypeVariation = PortraitRingStyle.HaloOf(Kind, State);
        Disc.ThemeTypeVariation = PortraitRingStyle.DiscOf(Kind, State);
    }
}
