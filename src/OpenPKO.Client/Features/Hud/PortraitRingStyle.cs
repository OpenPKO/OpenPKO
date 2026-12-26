using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class PortraitRingStyle
{
    private const int DiscBorderWidth = 2;

    private const float PartyOpacity = 0.875f;

    private static readonly StringName PanelType = "Panel";

    private static readonly IReadOnlyList<RingVariation> Variations =
    [
        new(HudFrameKind.Player, PortraitRingState.Normal, "HudPortraitHalo", "HudPortraitDisc"),
        new(HudFrameKind.Player, PortraitRingState.Leader, "HudPortraitHaloLeader", "HudPortraitDiscLeader"),
        new(HudFrameKind.Player, PortraitRingState.Dead, "HudPortraitHaloDead", "HudPortraitDiscDead"),
        new(HudFrameKind.Party, PortraitRingState.Normal, "HudPartyPortraitHalo", "HudPartyPortraitDisc"),
        new(HudFrameKind.Party, PortraitRingState.Leader, "HudPartyPortraitHaloLeader", "HudPartyPortraitDiscLeader"),
        new(HudFrameKind.Party, PortraitRingState.Dead, "HudPartyPortraitHaloDead", "HudPartyPortraitDiscDead")
    ];

    private static readonly IReadOnlyList<RingGeometry> Geometries =
    [
        new(Kind: HudFrameKind.Player, HaloRadius: 48, DiscRadius: 43, Shadow: ThemeRegistry.HudPortraitShadow,
            Opacity: 1f),
        new(Kind: HudFrameKind.Party, HaloRadius: 25, DiscRadius: 22, Shadow: ThemeRegistry.HudPartyPortraitShadow,
            Opacity: PartyOpacity)
    ];

    public static StringName HaloOf(HudFrameKind kind, PortraitRingState state)
    {
        return Find(kind, state).Halo;
    }

    public static StringName DiscOf(HudFrameKind kind, PortraitRingState state)
    {
        return Find(kind, state).Disc;
    }

    public static void Build(Theme theme, ThemeContext context)
    {
        var accent = context.Get(ThemeRegistry.HudAccent);
        var halo = context.Get(ThemeRegistry.HudPortraitHalo);
        var haloLeader = context.Get(ThemeRegistry.HudPortraitHaloLeader);
        var shadow = context.Get(ThemeRegistry.HudShadow);

        foreach (var geometry in Geometries)
        {
            var normal = Find(geometry.Kind, PortraitRingState.Normal);
            var leader = Find(geometry.Kind, PortraitRingState.Leader);
            var dead = Find(geometry.Kind, PortraitRingState.Dead);
            var shape = context.Get(geometry.Shadow);
            var haloShadow = ScaleOpacity(shadow, geometry);

            AddPanel(theme, normal.Halo, null,
                CreateHalo(geometry, shape, ScaleOpacity(halo, geometry), haloShadow));
            AddPanel(theme, leader.Halo, normal.Halo,
                CreateHalo(geometry, shape, ScaleOpacity(haloLeader, geometry), haloShadow));
            AddPanel(theme, dead.Halo, normal.Halo,
                CreateHalo(geometry, shape, Colors.Transparent, haloShadow));

            AddPanel(theme, normal.Disc, null, CreateDisc(geometry,
                context.Get(ThemeRegistry.HudPortraitBackground), context.Get(ThemeRegistry.HudPortraitBorder)));
            AddPanel(theme, leader.Disc, normal.Disc, CreateDisc(geometry,
                context.Get(ThemeRegistry.HudPortraitBackground), accent));
            AddPanel(theme, dead.Disc, normal.Disc, CreateDisc(geometry,
                context.Get(ThemeRegistry.HudPortraitBackgroundDead),
                context.Get(ThemeRegistry.HudPortraitBorderDead)));
        }
    }

    private static RingVariation Find(HudFrameKind kind, PortraitRingState state)
    {
        return Variations.First(variation => variation.Kind == kind && variation.State == state);
    }

    private static Color ScaleOpacity(Color color, RingGeometry geometry)
    {
        return new Color(color, color.A * geometry.Opacity);
    }

    private static void AddPanel(Theme theme, StringName name, StringName? baseName, StyleBox box)
    {
        theme.SetTypeVariation(name, baseName ?? PanelType);
        theme.SetStylebox("panel", name, box);
    }

    private static StyleBoxFlat CreateHalo(RingGeometry geometry, ThemeShadow shape, Color background, Color shadow)
    {
        var box = new StyleBoxFlat
        {
            BgColor = background,
            ShadowColor = shadow,
            ShadowSize = shape.Size,
            ShadowOffset = shape.Offset,
            CornerDetail = StyleBoxFactory.CornerDetail
        };

        box.SetCornerRadiusAll(geometry.HaloRadius);

        return box;
    }

    private static StyleBoxFlat CreateDisc(RingGeometry geometry, Color background, Color border)
    {
        var box = new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            CornerDetail = StyleBoxFactory.CornerDetail
        };

        box.SetBorderWidthAll(DiscBorderWidth);
        box.SetCornerRadiusAll(geometry.DiscRadius);

        return box;
    }

    private record RingVariation(HudFrameKind Kind, PortraitRingState State, StringName Halo, StringName Disc);

    private record RingGeometry(
        HudFrameKind Kind,
        int HaloRadius,
        int DiscRadius,
        ShadowKey Shadow,
        float Opacity);
}
