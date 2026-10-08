using System.Collections.Generic;
using System.Linq;

namespace Top.Client.UI.Theming;

public static class ThemeRegistry
{
    public static readonly ColorKey TextPrimary = new(
        "text.primary",
        "Main text on windows. The text of a secondary button under the pointer.");

    public static readonly ColorKey TextSecondary = new(
        "text.secondary",
        "Second text on windows. The text of a secondary button at rest.");

    public static readonly ColorKey TextDisabled = new(
        "text.disabled",
        "Text of a disabled control on a window, for example a disabled secondary button.");

    public static readonly ColorKey TextOnAccent = new(
        "text.on-accent",
        "Text on an accent background, for example the text of a primary button.");

    public static readonly ColorKey TextOnAccentDisabled = new(
        "text.on-accent.disabled",
        "Text of a disabled primary button.");

    public static readonly ColorKey TextOnDestructive = new(
        "text.on-destructive",
        "Text on a destructive background, for example the text of a destructive button.");

    public static readonly ColorKey TextOnDestructiveDisabled = new(
        "text.on-destructive.disabled",
        "Text of a disabled destructive button.");

    public static readonly ColorKey AccentNormal = new(
        "accent.normal",
        "The background of the one primary action in a view: the primary button.");

    public static readonly ColorKey AccentHover = new(
        "accent.hover",
        "Background of a primary button under the pointer and while it is pressed.");

    public static readonly ColorKey AccentDisabled = new(
        "accent.disabled",
        "Background of a disabled primary button.");

    public static readonly ColorKey DestructiveNormal = new(
        "destructive.normal",
        "Background of an action that deletes or ends something: the destructive button.");

    public static readonly ColorKey DestructiveHover = new(
        "destructive.hover",
        "Background of a destructive button under the pointer and while it is pressed.");

    public static readonly ColorKey DestructiveDisabled = new(
        "destructive.disabled",
        "Background of a disabled destructive button.");

    public static readonly ColorKey ControlBackgroundHover = new(
        "control.background.hover",
        "Background of a control with no background at rest, under the pointer. For example a secondary button.");

    public static readonly ColorKey ControlBorder = new(
        "control.border",
        "Border of a control with no background, for example a secondary button.");

    public static readonly ColorKey ControlBorderHover = new(
        "control.border.hover",
        "Border of a secondary button under the pointer and while it is pressed.");

    public static readonly ColorKey ControlBorderDisabled = new(
        "control.border.disabled",
        "Border of a disabled secondary button.");

    public static readonly ColorKey FocusRing = new(
        "focus.ring",
        "Ring around the control that has the keyboard focus.");

    public static readonly ColorKey RaisedShadowColor = new(
        "shadow.raised.color",
        "Colour of the shadow under controls that stand above a scene background, for example a primary button on a scene.");

    public static readonly ColorKey WorldText = new(
        "world.text",
        "Text over the 3D world, for example the name of a character on its nameplate.");

    public static readonly ColorKey WorldTextOutline = new(
        "world.text.outline",
        "Outline of text over the 3D world. It keeps the text readable over any ground.");

    public static readonly ColorKey WorldTextGuild = new(
        "world.text.guild",
        "Guild name and motto on a nameplate.");

    public static readonly ColorKey WorldBarBackground = new(
        "world.bar.background",
        "Empty part of a bar over the 3D world, for example the health bar on a nameplate.");

    public static readonly ColorKey HealthHigh = new(
        "data.health.high",
        "Health bar and health numbers on a nameplate at full health. The colour changes gradually to data.health.middle at half health.");

    public static readonly ColorKey HealthMiddle = new(
        "data.health.middle",
        "Health bar and health numbers on a nameplate at half health.");

    public static readonly ColorKey HealthLow = new(
        "data.health.low",
        "Health bar and health numbers on a nameplate at no health. The colour changes gradually to data.health.middle at half health.");

    public static readonly FontKey Body = new(
        "body",
        "Body text and the text of buttons in popups and windows. A wider face can overflow fixed slots.",
        [FontWeight.Regular, FontWeight.Bold]);

    public static readonly FontKey Caps = new(
        "caps",
        "Upper-case words, for example the buttons on a scene. A wider face can overflow fixed slots.",
        [FontWeight.Bold]);

    public static readonly FontKey World = new(
        "world",
        "Text over the 3D world, for example the names on nameplates. A wider face can overflow fixed slots.",
        [FontWeight.Regular]);

    public static readonly ShapeKey ButtonRadius = new(
        "radius.button",
        "Corner radius of buttons, in pixels. A value larger than half the height gives fully round ends.");

    public static readonly ShapeKey BorderWidth = new(
        "border.width",
        "Width of control borders, for example the border of a secondary button, in pixels.");

    public static readonly ShapeKey FocusRingWidth = new(
        "focus.ring.width",
        "Width of the keyboard focus ring, in pixels.");

    public static readonly ShadowKey RaisedShadow = new(
        "shadow.raised",
        "Offset and size of the shadow under controls that stand above a scene background, for example a primary button on a scene, in pixels.");

    public static readonly IReadOnlyList<ThemeKey> All =
    [
        TextPrimary, TextSecondary, TextDisabled,
        TextOnAccent, TextOnAccentDisabled, TextOnDestructive, TextOnDestructiveDisabled,
        AccentNormal, AccentHover, AccentDisabled,
        DestructiveNormal, DestructiveHover, DestructiveDisabled,
        ControlBackgroundHover, ControlBorder, ControlBorderHover, ControlBorderDisabled,
        FocusRing, RaisedShadowColor,
        WorldText, WorldTextOutline, WorldTextGuild, WorldBarBackground,
        HealthHigh, HealthMiddle, HealthLow,
        Body, Caps, World,
        ButtonRadius, BorderWidth, FocusRingWidth, RaisedShadow
    ];

    public static readonly IReadOnlyDictionary<string, ThemeKey> ByName = All.ToDictionary(key => key.Name);
}
