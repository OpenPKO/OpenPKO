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

    public static readonly ColorKey TextLabel = new(
        "text.label",
        "Quiet detail text on windows, for example the error code under a popup message.");

    public static readonly ColorKey TextPlaceholder = new(
        "text.placeholder",
        "Placeholder text in an empty field.");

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
        "Border of a secondary button under the pointer and while it is pressed.",
        ControlBorder);

    public static readonly ColorKey ControlBorderDisabled = new(
        "control.border.disabled",
        "Border of a disabled secondary button.",
        ControlBorder);

    public static readonly ColorKey ControlTextDisabled = new(
        "control.text.disabled",
        "Text of a disabled plain button or check box, and the text of a field that cannot be edited.");

    public static readonly ColorKey ControlIcon = new(
        "control.icon",
        "The mark of a check box that is not checked, and the clear button of a field.");

    public static readonly ColorKey ControlChecked = new(
        "control.checked",
        "The mark of a check box that is checked.");

    public static readonly ColorKey ButtonBackground = new(
        "button.background",
        "Background of a plain button at rest, for example the Sort button of the inventory.");

    public static readonly ColorKey ButtonBackgroundHover = new(
        "button.background.hover",
        "Background of a plain button under the pointer and while it is pressed.");

    public static readonly ColorKey ButtonBackgroundDisabled = new(
        "button.background.disabled",
        "Background of a disabled plain button.");

    public static readonly ColorKey ButtonBorder = new(
        "button.border",
        "Border of a plain button at rest.");

    public static readonly ColorKey ButtonBorderHover = new(
        "button.border.hover",
        "Border of a plain button under the pointer and while it is pressed.");

    public static readonly ColorKey ButtonBorderDisabled = new(
        "button.border.disabled",
        "Border of a disabled plain button.");

    public static readonly ColorKey FieldBackground = new(
        "field.background",
        "Background of a text field.");

    public static readonly ColorKey FieldBackgroundReadOnly = new(
        "field.background.read-only",
        "Background of a text field that cannot be edited.");

    public static readonly ColorKey FieldBorder = new(
        "field.border",
        "Border of a text field.");

    public static readonly ColorKey FieldBorderReadOnly = new(
        "field.border.read-only",
        "Border of a text field that cannot be edited.");

    public static readonly ColorKey FieldSelection = new(
        "field.selection",
        "Background of the selected text in a field.");

    public static readonly ColorKey ScrollBarTrack = new(
        "scroll-bar.track",
        "The track of a scroll bar.");

    public static readonly ColorKey ScrollBarThumb = new(
        "scroll-bar.thumb",
        "The part of a scroll bar that moves, at rest.");

    public static readonly ColorKey ScrollBarThumbHover = new(
        "scroll-bar.thumb.hover",
        "The part of a scroll bar that moves, under the pointer.");

    public static readonly ColorKey ScrollBarThumbPressed = new(
        "scroll-bar.thumb.pressed",
        "The part of a scroll bar that moves, while it is dragged.");

    public static readonly ColorKey WindowBackground = new(
        "window.background",
        "Background of windows and popups.");

    public static readonly ColorKey WindowBorder = new(
        "window.border",
        "Border of windows and popups.");

    public static readonly ColorKey WindowHeaderBackground = new(
        "window.header.background",
        "Background of the title bar of a window, over the window background.");

    public static readonly ColorKey WindowHeaderBorder = new(
        "window.header.border",
        "Line under the title bar of a window.");

    public static readonly ColorKey WindowDivider = new(
        "window.divider",
        "Line above the footer of a window.");

    public static readonly ColorKey WindowShadowColor = new(
        "shadow.window.color",
        "Colour of the shadow under windows, for example the inventory.");

    public static readonly ColorKey ModalShadowColor = new(
        "shadow.modal.color",
        "Colour of the shadow under a popup that blocks the screen, for example a confirm popup.");

    public static readonly ColorKey Scrim = new(
        "scrim",
        "Layer that dims the screen behind a popup that blocks the screen.");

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
        "Body text, window titles, field text and the text of buttons in popups and windows. A wider face can overflow fixed slots.",
        [FontWeight.Regular, FontWeight.Medium, FontWeight.SemiBold, FontWeight.Bold]);

    public static readonly FontKey Mono = new(
        "mono",
        "Codes and numbers that must line up, for example the error code under a popup message. A wider face can overflow fixed slots.",
        [FontWeight.Medium]);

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

    public static readonly ShapeKey ControlRadius = new(
        "radius.control",
        "Corner radius of plain buttons, check boxes, fields and their focus rings, in pixels.");

    public static readonly ShapeKey WindowRadius = new(
        "radius.window",
        "Corner radius of windows and popups, in pixels.");

    public static readonly ShapeKey ScrollBarRadius = new(
        "radius.scroll-bar",
        "Corner radius of the track and the moving part of a scroll bar, in pixels.");

    public static readonly ShapeKey BorderWidth = new(
        "border.width",
        "Width of control borders, for example the border of a secondary button, in pixels.");

    public static readonly ShapeKey FocusRingWidth = new(
        "focus.ring.width",
        "Width of the keyboard focus ring, in pixels.");

    public static readonly ShadowKey RaisedShadow = new(
        "shadow.raised",
        "Offset and size of the shadow under controls that stand above a scene background, for example a primary button on a scene, in pixels.");

    public static readonly ShadowKey WindowShadow = new(
        "shadow.window",
        "Offset and size of the shadow under windows, for example the inventory, in pixels.");

    public static readonly ShadowKey ModalShadow = new(
        "shadow.modal",
        "Offset and size of the shadow under a popup that blocks the screen, for example a confirm popup, in pixels.");
        
    public static readonly CursorStateKey CursorNormal = new(
        "normal",
        "Default cursor: the pointer over empty UI and the world. Every other cursor falls back to it, so a theme must give it.");

    public static readonly CursorStateKey CursorActive = new(
        "active",
        "Link or button under the pointer, also a chair or a wall in the world.");

    public static readonly CursorStateKey CursorClick = new(
        "click",
        "Mission text in a memo.",
        CursorActive);

    public static readonly CursorStateKey CursorDrag = new(
        "drag",
        "Drag in progress, also the resize handles.");

    public static readonly CursorStateKey CursorVertical = new(
        "vertical",
        "Vertical drag handle.");

    public static readonly CursorStateKey CursorWait = new(
        "wait",
        "The client waits for the server.");

    public static readonly CursorStateKey CursorForbid = new(
        "forbid",
        "Scene event or item that the character cannot use, or a drop that fails.");

    public static readonly CursorStateKey CursorAttack = new(
        "attack",
        "Mouse on a character that can be attacked.");

    public static readonly CursorStateKey CursorSkill = new(
        "skill",
        "A skill is ready, also an area skill.");

    public static readonly CursorStateKey CursorLand = new(
        "land",
        "Walk from a ship to land.");

    public static readonly CursorStateKey CursorBoard = new(
        "board",
        "Board a ship. A scene event can name it.");

    public static readonly CursorStateKey CursorPick = new(
        "pick",
        "Mouse on an item that can be picked up.");

    public static readonly CursorStateKey CursorCamera = new(
        "camera",
        "The camera turns while the right mouse button is held.");

    public static readonly CursorStateKey CursorChat = new(
        "chat",
        "Mouse on an NPC that can talk.");

    public static readonly CursorStateKey CursorPlayer = new(
        "player",
        "Mouse on another player character.");

    public static readonly CursorStateKey CursorHide = new(
        "hide",
        "A scene event can name it.");

    public static readonly CursorStateKey CursorSearch = new(
        "search",
        "A scene event can name it.");

    public static readonly CursorStateKey CursorBlock = new(
        "block",
        "Mouse on a blocked terrain cell.");

    public static readonly CursorStateKey CursorRepair = new(
        "repair",
        "NPC repair state.");

    public static readonly CursorStateKey CursorFeed = new(
        "feed",
        "NPC feed state.");

    public static readonly IReadOnlyList<ThemeKey> All =
    [
        TextPrimary, TextSecondary, TextDisabled, TextLabel, TextPlaceholder,
        TextOnAccent, TextOnAccentDisabled, TextOnDestructive, TextOnDestructiveDisabled,
        AccentNormal, AccentHover, AccentDisabled,
        DestructiveNormal, DestructiveHover, DestructiveDisabled,
        ControlBackgroundHover, ControlBorder, ControlBorderHover, ControlBorderDisabled,
        ControlTextDisabled, ControlIcon, ControlChecked,
        ButtonBackground, ButtonBackgroundHover, ButtonBackgroundDisabled,
        ButtonBorder, ButtonBorderHover, ButtonBorderDisabled,
        FieldBackground, FieldBackgroundReadOnly, FieldBorder, FieldBorderReadOnly, FieldSelection,
        ScrollBarTrack, ScrollBarThumb, ScrollBarThumbHover, ScrollBarThumbPressed,
        WindowBackground, WindowBorder, WindowHeaderBackground, WindowHeaderBorder, WindowDivider,
        WindowShadowColor, ModalShadowColor, Scrim,
        FocusRing, RaisedShadowColor,
        WorldText, WorldTextOutline, WorldTextGuild, WorldBarBackground,
        HealthHigh, HealthMiddle, HealthLow,
        Body, Mono, Caps, World,
        ButtonRadius, ControlRadius, WindowRadius, ScrollBarRadius, BorderWidth, FocusRingWidth, RaisedShadow,
        WindowShadow, ModalShadow, CursorNormal, CursorActive, CursorClick, CursorDrag, CursorVertical, CursorWait, CursorForbid,
        CursorAttack, CursorSkill, CursorLand, CursorBoard, CursorPick, CursorCamera, CursorChat, CursorPlayer,
        CursorHide, CursorSearch, CursorBlock, CursorRepair, CursorFeed
    ];

    public static readonly IReadOnlyDictionary<string, ThemeKey> ByName = All.ToDictionary(key => key.Name);
}
