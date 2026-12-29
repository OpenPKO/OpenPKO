using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.UI.Theming;

public static class ThemeRegistry
{
    public static readonly ColorKey Ink = new(
        "ink",
        "Color of text and icons on windows. The text steps are this color in different alphas.");

    public static readonly ColorKey SurfaceWindow = new(
        "surface.window",
        "Background of windows, for example the inventory. Borders on windows mix ink into this color.");

    public static readonly ColorKey SurfaceField = new(
        "surface.field",
        "Background of a field on a window.");

    public static readonly ColorKey SurfaceRaised = new(
        "surface.raised",
        "Background of a panel that shows above a window, for example a dropdown menu.");

    public static readonly ColorKey Shadow = new(
        "shadow",
        "Color of shadows under windows and of the scrim. The shadow keys are this color in different alphas.");

    public static readonly ColorKey StatusError = new(
        "status.error",
        "Error text on windows, for example a requirement that the character does not meet. Also a bonus of less than 0 in the character info window.");

    public static readonly ColorKey StatusWarning = new(
        "status.warning",
        "Warning text on windows, for example a worn durability, the wait of the vault and a withdrawal in the vault log.");

    public static readonly ColorKey StatusSuccess = new(
        "status.success",
        "Success text on windows, for example the time left of an item with a time limit and a deposit in the vault log.");

    public static readonly ColorKey OverlayInk = new(
        "overlay.ink",
        "Color of text and lines over the 3D world and on scenes. The scene, HUD and loading text steps are this color in different alphas. Also the ring of the map button of the minimap, and the ring and the sign of the zoom and layers buttons of the big map.");

    public static readonly ColorKey OverlayShade = new(
        "overlay.shade",
        "Dark color of the backgrounds over the 3D world and on scenes, for example a row, a field, a toast and the HUD frame. The backgrounds are this color in different alphas. Also the disc of a pressed zoom or layers button of the big map, and the fill of a window bar button pressed or with its window open.");

    public static readonly ColorKey OverlayAccent = new(
        "overlay.accent",
        "Accent color over the 3D world and on scenes, for example the border of a selected row, the border of a toast and the progress bar of the loading screen.");

    public static readonly ColorKey OverlayDanger = new(
        "overlay.danger",
        "Color of a destructive action on scenes, for example the text and the border of a Delete button.");

    public static readonly ColorKey BorderFaint = new(
        "border.faint",
        "Weakest border step: disabled and read-only borders, dividers, the border of a ship row in the launch list, the border of the game panel of the craft window and of an idle die of the Crafting game. Not a role: the other border keys follow it.");

    public static readonly ColorKey BorderNormal = new(
        "border.normal",
        "Normal border step: borders of secondary buttons and fields at rest. Not a role: the other border keys follow it.");

    public static readonly ColorKey BorderStrong = new(
        "border.strong",
        "Strongest border step: borders under the pointer. Not a role: the other border keys follow it.");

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
        "The background of the one primary action in a view, the primary button, and the icon of the spend point button of the character info window.");

    public static readonly ColorKey AccentHover = new(
        "accent.hover",
        "Background of a primary button, and the icon of the spend point button of the character info window, under the pointer and while it is pressed.");

    public static readonly ColorKey AccentDisabled = new(
        "accent.disabled",
        "Background of a disabled primary button.");

    public static readonly ColorKey AccentText = new(
        "accent.text",
        "Accent text and icons on windows, for example the text of the bag unlock form and the icon of a toggled button. A light theme gives a darker step than accent.normal.");

    public static readonly ColorKey HighlightNormal = new(
        "highlight.normal",
        "The neutral highlight on windows: the focus ring, the mark of a checked check box, the line under the selected tab, and the fill and the thumb of a slider.");

    public static readonly ColorKey SceneHighlightNormal = new(
        "scene.highlight.normal",
        "The neutral highlight on scenes: the ring around the control on a scene that has the keyboard focus, for example a list row button.");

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
        "Background of a control with no background at rest, under the pointer. For example a secondary button. Also the background of the selected version in the changelog.");

    public static readonly ColorKey ControlBorder = new(
        "control.border",
        "Border of a control with no background, for example a secondary button.");

    public static readonly ColorKey ControlBorderHover = new(
        "control.border.hover",
        "Border of a secondary button under the pointer and while it is pressed.");

    public static readonly ColorKey ControlBorderDisabled = new(
        "control.border.disabled",
        "Border of a disabled secondary button.");

    public static readonly ColorKey ControlTextDisabled = new(
        "control.text.disabled",
        "Text of a disabled plain button or check box, and the text of a field that cannot be edited.");

    public static readonly ColorKey ControlIcon = new(
        "control.icon",
        "The border of the box of a check box that is not checked, and the clear button of a field.");

    public static readonly ColorKey ControlChecked = new(
        "control.checked",
        "The filled box of a check box that is checked. The check mark in it is open and shows the background.");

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

    public static readonly ColorKey SliderTrack = new(
        "slider.track",
        "Empty part of the track of a slider, for example a volume slider in the settings window.");

    public static readonly ColorKey SliderFill = new(
        "slider.fill",
        "Filled part of the track of a slider, from its start to the thumb.");

    public static readonly ColorKey SliderThumb = new(
        "slider.thumb",
        "The part of a slider that moves.");

    public static readonly ColorKey SliderThumbDisabled = new(
        "slider.thumb.disabled",
        "The part of a disabled slider that moves.");

    public static readonly ColorKey SliderTick = new(
        "slider.tick",
        "The marks under the track of a slider, one at each step.");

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
        "Line above the footer of a window, the line under the target name of the player menu, and the lines at the two sides of the timer ring of the fight invite, the line after each section header of the character info window, and the line between the two sides of the trade window.");

    public static readonly ColorKey WindowShadowColor = new(
        "window.shadow",
        "Color of the shadow under windows, for example the inventory.");

    public static readonly ColorKey ModalShadowColor = new(
        "modal.shadow",
        "Color of the shadow under a popup that blocks the screen, for example a confirm popup.");

    public static readonly ColorKey Scrim = new(
        "scrim",
        "Layer that dims the screen behind a popup that blocks the screen, and behind the game menu.");

    public static readonly ColorKey FocusRing = new(
        "focus.ring",
        "Ring around the control on a window that has the keyboard focus, and the border of the selected ship in the launch list and of the selected version in the changelog. Also the ring around the thumb of a slider under the pointer.");

    public static readonly ColorKey RaisedShadowColor = new(
        "raised.shadow",
        "Color of the shadow under controls that stand above a scene background, for example a primary button on a scene.");

    public static readonly ColorKey ControlBackgroundToggled = new(
        "control.background.toggled",
        "Background of a window control that is toggled on, for example the lock button of the inventory while the bag is locked.");

    public static readonly ColorKey DropdownBackground = new(
        "dropdown.background",
        "Background of a dropdown menu, for example the sort menu of the inventory.");

    public static readonly ColorKey DropdownBorder = new(
        "dropdown.border",
        "Border of a dropdown menu.");

    public static readonly ColorKey DropdownShadowColor = new(
        "dropdown.shadow",
        "Color of the shadow under a dropdown menu.");

    public static readonly ColorKey SceneTextPrimary = new(
        "scene.text.primary",
        "Main text on scenes, for example the text in a scene field and a menu item under the pointer. Also the icon of a window bar button at rest.");

    public static readonly ColorKey SceneAccentText = new(
        "scene.accent.text",
        "Accent text on scenes, for example the title of the form that adds a server.");

    public static readonly ColorKey SceneTextSecondary = new(
        "scene.text.secondary",
        "Second text on scenes, for example a menu item, a scene action and a field label at rest.");

    public static readonly ColorKey SceneTextTertiary = new(
        "scene.text.tertiary",
        "Quiet text and icons on scenes, for example the detail line of a list row and the icon buttons in a row.");

    public static readonly ColorKey SceneTextPlaceholder = new(
        "scene.text.placeholder",
        "Placeholder text in an empty field on a scene.");

    public static readonly ColorKey SceneTextDisabled = new(
        "scene.text.disabled",
        "Text of a disabled button on a scene, for example a disabled scene action or menu item. Also the text and the ring of a disabled zoom or layers button of the big map, and the icon of a disabled window bar button.");

    public static readonly ColorKey SceneFieldTextReadOnly = new(
        "scene.field.text.read-only",
        "Text of a scene field that cannot be edited.");

    public static readonly ColorKey SceneDestructiveText = new(
        "scene.destructive.text",
        "Text of a destructive control on a scene under the pointer, for example Exit in a menu. Also the selection mark of that menu item, and the lines of the zone banner for a PK zone.");

    public static readonly ColorKey SceneControlBackgroundHover = new(
        "scene.control.background.hover",
        "Background of a control on a scene with no background at rest, under the pointer. For example the action row at the end of a list.");

    public static readonly ColorKey SceneDestructiveBackground = new(
        "scene.destructive.background",
        "Background of the delete question under a list row.");

    public static readonly ColorKey SceneDestructiveBackgroundHover = new(
        "scene.destructive.background.hover",
        "Background of a destructive icon button in a list row under the pointer, for example the delete button.");

    public static readonly ColorKey SceneDestructiveBorder = new(
        "scene.destructive.border",
        "Border of the delete question under a list row.");

    public static readonly ColorKey SceneRowBorder = new(
        "scene.row.border",
        "Border of list rows and of the search field on scenes. Also the border of the character portraits and of the model panel in character creation.");

    public static readonly ColorKey SceneRowBorderDashed = new(
        "scene.row.border.dashed",
        "Dashed border of the action row at the end of a list.");

    public static readonly ColorKey SceneFieldBackground = new(
        "scene.field.background",
        "Background of a text field on a scene, for example the login fields.");

    public static readonly ColorKey SceneFieldBorder = new(
        "scene.field.border",
        "Line under a text field on a scene.");

    public static readonly ColorKey SceneRowBackground = new(
        "scene.row.background",
        "Background of a list row on a scene, for example a server row. Also the plates of the clock, the coordinates and the area name on the minimap, and the plate of the cursor coordinates on the big map, the character portraits and the model panel in character creation.");

    public static readonly ColorKey SceneRowBackgroundSelected = new(
        "scene.row.background.selected",
        "Background of the selected list row on a scene.");

    public static readonly ColorKey SceneRowBorderSelected = new(
        "scene.row.border.selected",
        "Border of the selected list row on a scene.");

    public static readonly ColorKey SceneScrollBarThumb = new(
        "scene.scroll-bar.thumb",
        "The part of the scroll bar of a scene list that moves, at rest.");

    public static readonly ColorKey SceneScrollBarThumbHover = new(
        "scene.scroll-bar.thumb.hover",
        "The part of the scroll bar of a scene list that moves, under the pointer.");

    public static readonly ColorKey SceneScrollBarThumbPressed = new(
        "scene.scroll-bar.thumb.pressed",
        "The part of the scroll bar of a scene list that moves, while it is dragged.");

    public static readonly ColorKey SelectionMarkShadowColor = new(
        "selection-mark.shadow",
        "Color of the glow around the selection mark of a menu item.");

    public static readonly ColorKey SceneTextError = new(
        "scene.text.error",
        "Error text on scenes, for example a wrong security code under the code fields.");

    public static readonly ColorKey SceneScrim = new(
        "scene.scrim",
        "Layer that dims a scene behind a form on the scene, the same role as scrim on windows. For example the security code form on the character select screen.");

    public static readonly ColorKey SceneHeaderDivider = new(
        "scene.header.divider",
        "Line between the account and the log out button at the top of the character select screen, and line under the version in the main menu at rest.");

    public static readonly ColorKey SceneServerLineText = new(
        "scene.server-line.text",
        "Server name in the line above a menu step and under the account name on the character select screen.");

    public static readonly ColorKey SceneFormBackground = new(
        "scene.form.background",
        "Background of a form on a scene, for example the form that adds a server.");

    public static readonly ColorKey SceneFormBorder = new(
        "scene.form.border",
        "Border of a form on a scene. The title of the form uses accent.normal.");

    public static readonly ColorKey SceneFormFieldBackground = new(
        "scene.form.field.background",
        "Background of a text field in a form on a scene.");

    public static readonly ColorKey SceneFormFieldBorder = new(
        "scene.form.field.border",
        "Line under a text field in a form on a scene.");

    public static readonly ColorKey SceneStandNameplateBackground = new(
        "scene.stand-nameplate.background",
        "Background of the nameplate over a character on the character select screen.");

    public static readonly ColorKey SceneStandNameplateBackgroundSelected = new(
        "scene.stand-nameplate.background.selected",
        "Background of the nameplate over the selected character.");

    public static readonly ColorKey SceneStandNameplateBackgroundFaded = new(
        "scene.stand-nameplate.background.faded",
        "Background of the nameplates of the other characters while a form is open on the character select screen.");

    public static readonly ColorKey SceneStandNameplateBorder = new(
        "scene.stand-nameplate.border",
        "Border of the nameplate over a character on the character select screen.");

    public static readonly ColorKey SceneStandNameplateBorderSelected = new(
        "scene.stand-nameplate.border.selected",
        "Border of the nameplate over the selected character.");

    public static readonly ColorKey SceneStandNameplateBorderFaded = new(
        "scene.stand-nameplate.border.faded",
        "Border of the nameplates of the other characters while a form is open on the character select screen.");

    public static readonly ColorKey SceneAccentRing = new(
        "scene.accent.ring",
        "Dotted lines of the class tree on the character creation screen that lead from a class to its advanced classes.");

    public static readonly ColorKey SceneRoundButtonBorder = new(
        "scene.round-button.border",
        "Edge of a round icon button on scenes, for example the turn buttons of the character creation screen.");

    public static readonly ColorKey SceneCharacterDescriptionRowDivider = new(
        "scene.character-description-row.divider",
        "Line under each character row of the race intro on the character creation screen.");

    public static readonly ColorKey SceneTextShadowColor = new(
        "scene.text.shadow",
        "Color of the shadow under large text on scenes, for example the step titles and the wordmark.");

    public static readonly ColorKey SceneTextSmallShadowColor = new(
        "scene.text.shadow.small",
        "Color of the shadow under small text on scenes, for example the server line and an error line.");

    public static readonly ColorKey WorldTextTeam = new(
        "world.text.team",
        "Name of a team member on a nameplate.");

    public static readonly ColorKey WorldTextNpc = new(
        "world.text.npc",
        "Name of an NPC on a nameplate.");

    public static readonly ColorKey WorldTextEnemy = new(
        "world.text.enemy",
        "Name of a PK enemy on a nameplate.");

    public static readonly ColorKey WorldTextOutline = new(
        "world.text.outline",
        "Outline around the texts of a nameplate, so that they stay readable over a bright ground. Also the edge of the bars of a nameplate, the line between them and the outline of the team leader crown.");

    public static readonly ColorKey WorldBarBackground = new(
        "world.bar.background",
        "Empty part of the durability bar in the nameplate of a ship, and the box behind the name of an item on the ground.");

    public static readonly ColorKey WorldBarBorder = new(
        "world.bar.border",
        "Dark edge around the durability bar in the nameplate of a ship.");

    public static readonly ColorKey WorldResource = new(
        "world.resource",
        "Bar fill and kind word on the nameplate of a resource or a building.");

    public static readonly ColorKey GroundMarkHarmful = new(
        "ground-mark.harmful",
        "Red of a mark on the ground for a harmful skill: the attack sign ring for a harmful skill or the default skill, and the area marker of a harmful area skill.");

    public static readonly ColorKey GroundMarkHelpful = new(
        "ground-mark.helpful",
        "Blue of a mark on the ground for a helpful skill: the area marker of a helpful area skill. Lighter than ground-mark.helpful.strong, so that the edge shows on dark ground.");

    public static readonly ColorKey GroundMarkHelpfulStrong = new(
        "ground-mark.helpful.strong",
        "Strong blue of a mark on the ground for a helpful skill: the attack sign ring for a helpful skill.");

    public static readonly ColorKey AttackSignRingHarmful = new(
        "attack-sign.ring.harmful",
        "Ring on the ground under a character after a click with a harmful skill or the default skill on it.");

    public static readonly ColorKey AttackSignRingHelpful = new(
        "attack-sign.ring.helpful",
        "Ring on the ground under a character after a click with a helpful skill on it.");

    public static readonly ColorKey AttackSignRingResource = new(
        "attack-sign.ring.resource",
        "Ring on the ground under a resource after a click with a life skill on it.");

    public static readonly ColorKey FollowRingEdge = new(
        "follow-ring.edge",
        "Ring on the ground under the player that the main character follows.");

    public static readonly ColorKey SkillRangeIndicatorEdge = new(
        "skill-range-indicator.edge",
        "Thin ring on the ground around the character at the attack range of the armed skill.");

    public static readonly ColorKey SkillRangeIndicatorFill = new(
        "skill-range-indicator.fill",
        "Light fill on the ground inside the skill range indicator.");

    public static readonly ColorKey SkillRangeIndicatorWalkLine = new(
        "skill-range-indicator.walk-line",
        "Dashed line on the ground from the character to the stop point, and the small ring at the stop point, while the pointer or its target is out of the attack range of the armed skill.");

    public static readonly ColorKey HpHigh = new(
        "data.hp.high",
        "HP bar at more than half HP on the HUD and on a nameplate, and the HP of the character info window.");

    public static readonly ColorKey HpMiddle = new(
        "data.hp.middle",
        "HP bar at half HP or less on the HUD and on a nameplate.");

    public static readonly ColorKey HpLow = new(
        "data.hp.low",
        "HP bar at low HP on the HUD and on a nameplate, the HP bar of a monster on a nameplate and the text DEAD.");

    public static readonly ColorKey LevelHighest = new(
        "data.level.highest",
        "Name of a monster on a nameplate at 7 or more levels over the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey LevelHigher = new(
        "data.level.higher",
        "Name of a monster on a nameplate at 5 or 6 levels over the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey LevelHigh = new(
        "data.level.high",
        "Name of a monster on a nameplate at 3 or 4 levels over the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey LevelLow = new(
        "data.level.low",
        "Name of a monster on a nameplate at 3 or 4 levels under the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey LevelLower = new(
        "data.level.lower",
        "Name of a monster on a nameplate at 5 or 6 levels under the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey LevelLowest = new(
        "data.level.lowest",
        "Name of a monster on a nameplate at 7 or more levels under the player. Also a monster level in the monster list and the spawn area of the big map, by the same level difference.");

    public static readonly ColorKey HudText = new(
        "hud.text",
        "Main text of the HUD: names, HP numbers and the text of tips. Also the name and the level on a nameplate, and the count on the name of an item on the ground.");

    public static readonly ColorKey HudTextShadow = new(
        "hud.text.shadow",
        "Shadow under HUD text, so that it stays readable over the 3D world.");

    public static readonly ColorKey HudTextDead = new(
        "hud.text.dead",
        "Name of a dead player or party member.");

    public static readonly ColorKey HudJobText = new(
        "hud.job.text",
        "Job name under the name of the player, and the ship name in the nameplate of a ship.");

    public static readonly ColorKey HudVitalsText = new(
        "hud.vitals.text",
        "HP numbers of a party member.");

    public static readonly ColorKey HudVitalsTextMaximum = new(
        "hud.vitals.text.maximum",
        "Maximum HP next to the HP of the player, and the durability and fuel amounts of the ship at sea.");

    public static readonly ColorKey HudLevelText = new(
        "hud.level.text",
        "Level of a party member and of the fairy.");

    public static readonly ColorKey HudBorder = new(
        "hud.border",
        "Border of a tip, and of the decline button of an invite.");

    public static readonly ColorKey HudTipBackground = new(
        "hud.tip.background",
        "Background of the tip that shows over a bar of the HUD.");

    public static readonly ColorKey HudTipKeyText = new(
        "hud.tip.text.key",
        "Name of the value in a tip, for example HP, and of a ship bar at sea, for example Durability.");

    public static readonly ColorKey HudFrameBackground = new(
        "hud.frame.background",
        "Color of the background behind the player frame, a party frame, the fairy frame and the ship frame at sea. The background fades out to the right.");

    public static readonly ColorKey HudAccent = new(
        "hud.accent",
        "Gold of the HUD: the party leader, the title of the small tooltip and the accept button of an invite. Also the guild line and the team leader crown on a nameplate, and the NPC name in the tip of the big map. Also the ring and the sign of a zoom or layers button of the big map on hover, pressed or with the layer list open, and a checked box of the layer list. Also the edge and the icon of a window bar button on hover, pressed or with its window open.");

    public static readonly ColorKey HudAccentHover = new(
        "hud.accent.hover",
        "Accept button of an invite under the pointer.");

    public static readonly ColorKey HudAccentText = new(
        "hud.accent.text",
        "Text on the accept button of an invite, and the check mark of a checked box of the layer list of the big map.");

    public static readonly ColorKey HudShadow = new(
        "hud.shadow",
        "Shadow under the portrait ring, an invite card, the map button of the minimap and the zoom and layers buttons of the big map.");

    public static readonly ColorKey HudPortraitBackground = new(
        "hud.portrait.background",
        "Disc behind a portrait, the level hexagon, the level cell of a nameplate, the north mark and the map button of the minimap, and the zoom and layers buttons of the big map.");

    public static readonly ColorKey HudPortraitBorder = new(
        "hud.portrait.border",
        "Border of the portrait disc and of the level hexagon.");

    public static readonly ColorKey HudPortraitBackgroundDead = new(
        "hud.portrait.background.dead",
        "Disc behind the portrait of a dead character.");

    public static readonly ColorKey HudPortraitBorderDead = new(
        "hud.portrait.border.dead",
        "Border of the portrait disc of a dead character.");

    public static readonly ColorKey HudPortraitHalo = new(
        "hud.portrait.halo",
        "Halo around a portrait.");

    public static readonly ColorKey HudPortraitHaloLeader = new(
        "hud.portrait.halo.leader",
        "Halo around the portrait of a party leader.");

    public static readonly ColorKey HudBarTrack = new(
        "hud.bar.track",
        "Empty part of a bar of the HUD and of a nameplate.");

    public static readonly ColorKey HudBarTrackExperience = new(
        "hud.bar.track.experience",
        "Empty part of the experience line.");

    public static readonly ColorKey HudBarHighlight = new(
        "hud.bar.highlight",
        "Light line on the top edge of the HP bar of the player and of the durability and fuel bars at sea.");

    public static readonly ColorKey HudFairyOrbInner = new(
        "hud.fairy.orb.inner",
        "Centre of the orb of the fairy frame.");

    public static readonly ColorKey HudFairyOrbOuter = new(
        "hud.fairy.orb.outer",
        "Edge of the orb of the fairy frame.");

    public static readonly ColorKey HudFairyOrbRing = new(
        "hud.fairy.orb.ring",
        "Ring around the orb of the fairy frame.");

    public static readonly ColorKey HudInviteBackground = new(
        "hud.invite.background",
        "Background of an invite card.");

    public static readonly ColorKey HudInviteBorder = new(
        "hud.invite.border",
        "Border of an invite card.");

    public static readonly ColorKey HudInviteStrip = new(
        "hud.invite.strip",
        "Strip with the title at the top of an invite card.");

    public static readonly ColorKey HudInviteTextPrimary = new(
        "hud.invite.text.primary",
        "Text of an invite.");

    public static readonly ColorKey HudInviteTextSecondary = new(
        "hud.invite.text.secondary",
        "Title in the strip of an invite card.");

    public static readonly ColorKey HudInviteTextTertiary = new(
        "hud.invite.text.tertiary",
        "Seconds left in the strip of an invite card.");

    public static readonly ColorKey HudInviteDeclineText = new(
        "hud.invite.decline.text",
        "Text of the decline button of an invite.");

    public static readonly ColorKey HudInviteDeclineBackgroundHover = new(
        "hud.invite.decline.background.hover",
        "Decline button of an invite under the pointer.");

    public static readonly ColorKey HudInviteMeterFill = new(
        "hud.invite.meter.fill",
        "Time left on an invite.");

    public static readonly ColorKey HudInviteMeterBackground = new(
        "hud.invite.meter.background",
        "Time that has passed on an invite.");

    public static readonly ColorKey FightInviteWindowTimerTrack = new(
        "fight-invite-window.timer.track",
        "Timer ring of the fight invite, where the time has passed.");

    public static readonly ColorKey FightInviteWindowTimerFill = new(
        "fight-invite-window.timer.fill",
        "Time left on the timer ring of the fight invite.");

    public static readonly ColorKey FightInviteWindowLevelBackground = new(
        "fight-invite-window.level.background",
        "Plate behind the level of a member on the fight invite.");

    public static readonly ColorKey HudBarTrail = new(
        "hud.bar.trail",
        "Part of the HP bar of the HUD or of a nameplate that the character has just lost.");

    public static readonly ColorKey Sp = new(
        "data.sp",
        "SP bar of the HUD and of a nameplate, and the SP of the character info window.");

    public static readonly ColorKey Experience = new(
        "data.experience",
        "Experience line and experience percent of the HUD, and the EXP percent of the character info window.");

    public static readonly ColorKey TextTertiary = new(
        "text.tertiary",
        "Third text on windows, for example the slot count of a bag, a tab of the inventory that is not selected and the chance of a filtered item in the monster info window.");

    public static readonly ColorKey TextMarkupNpc = new(
        "text.markup.npc",
        "Name of an NPC in marked text on windows, for example in the text of an NPC dialog. The legacy tag <b…>.");

    public static readonly ColorKey TextMarkupPlace = new(
        "text.markup.place",
        "Name of a place in marked text on windows. The legacy tag <p…>, and a <j…> tag with no valid coordinates.");

    public static readonly ColorKey TextMarkupItem = new(
        "text.markup.item",
        "Name of an item in marked text on windows. The legacy tag <y…>.");

    public static readonly ColorKey TextMarkupTarget = new(
        "text.markup.target",
        "A target in marked text on windows, for example a monster to defeat. The legacy tag <r…>.");

    public static readonly ColorKey TextMarkupMuted = new(
        "text.markup.muted",
        "Muted words in marked text on windows. The legacy tag <g…>.");

    public static readonly ColorKey TextLink = new(
        "text.link",
        "A link in text on windows, for example a coordinate link in the text of an NPC dialog. The legacy tag <j…(x, y)>.");

    public static readonly ColorKey InventoryCharacterPreviewBackground = new(
        "inventory.character-preview.background",
        "Background of the character preview between the two gear columns of the inventory.");

    public static readonly ColorKey InventoryDivider = new(
        "inventory.divider",
        "Line between the gear and the bags of the inventory, and the line above the currency row.");

    public static readonly ColorKey InventoryTabIndicator = new(
        "inventory.tab.indicator",
        "Line under the selected tab of the inventory, for example Gear.");

    public static readonly ColorKey BagUnlockFormBackground = new(
        "bag-unlock-form.background",
        "Background of the bag unlock form while the bag is locked. Its text uses accent.normal.");

    public static readonly ColorKey BagUnlockFormBorder = new(
        "bag-unlock-form.border",
        "Line under the bag unlock form while the bag is locked.");

    public static readonly ColorKey DeathWindowNoticeBackground = new(
        "death-window.notice.background",
        "Background of the notice with the next step in the death window of a sunk ship.");

    public static readonly ColorKey DeathWindowNoticeBorder = new(
        "death-window.notice.border",
        "Border of the notice with the next step in the death window of a sunk ship.");

    public static readonly ColorKey LaunchListThumbnailBackground = new(
        "launch-list.thumbnail.background",
        "Background of the ship render in a row of the launch list.");

    public static readonly ColorKey ItemCellBackground = new(
        "item-cell.background",
        "Background of an item cell in the inventory and of a skill icon cell in the skill window.");

    public static readonly ColorKey ItemCellBorder = new(
        "item-cell.border",
        "Border of an item cell in the inventory, and the border over the skill art of a skill icon cell.");

    public static readonly ColorKey ItemCellSlotIcon = new(
        "item-cell.slot-icon",
        "Icon of the slot in an empty equipment cell, for example a ring in the ring cell.");

    public static readonly ColorKey ItemCellOverlayBlocked = new(
        "item-cell.overlay.blocked",
        "Diagonal lines over a bag cell that is blocked, past the size of the bag.");

    public static readonly ColorKey ItemCellCooldownBackground = new(
        "item-cell.cooldown.background",
        "Layer over an item cell, a skill icon cell or a slot of the hotbar while the item or the skill cannot be used again. Also the fill of a state icon that grows from the top as the time of the state runs out.");

    public static readonly ColorKey ItemCellCountText = new(
        "item-cell.count.text",
        "Stack count in the corner of an item cell and of an item slot of the hotbar.");

    public static readonly ColorKey ItemCellCountShadowColor = new(
        "item-cell.count.shadow",
        "Color of the shadow under the stack count of an item cell and of an item slot of the hotbar, under the key of a slot of the hotbar, and under the time left and the level of a state icon.");

    public static readonly ColorKey ItemCellTintFaded = new(
        "item-cell.tint.faded",
        "Tint over the icon of a dragged item in its cell, over the cells that cannot take the dragged item, and over the icon of a skill dragged from the skill window. White with alpha fades them.");

    public static readonly ColorKey ItemCellIconDisabled = new(
        "item-cell.icon.disabled",
        "Tint over the grey icon of an item that does not work: its time limit has ended, or the server marks it not valid, for example at durability 0 or fairy stamina 0. Also the tint over the grey art of an inactive skill in a skill icon cell and in a slot of the hotbar.");

    public static readonly ColorKey ToggleFrameCorner = new(
        "toggle-frame.corner",
        "Four gold corners of the toggle frame inside a slot of the hotbar and a skill icon cell while the toggle skill is on, and inside an equipment cell and the slots of the hotbar with its item while the item is charged. The corners move 1 pixel out and back each 0.1 s.");

    public static readonly ColorKey ToggleFrameCornerShadow = new(
        "toggle-frame.corner.shadow",
        "1 pixel dark edge around each corner of the toggle frame.");

    public static readonly ColorKey HotbarSlotCellBackground = new(
        "hotbar-slot-cell.background",
        "Dark fill of a slot of the hotbar, also of an empty slot, of the page sign of the main bar, of a state icon and of a window bar button at rest or on hover.");

    public static readonly ColorKey HotbarSlotCellBorder = new(
        "hotbar-slot-cell.border",
        "Edge of a slot of the hotbar, of the page sign of the main bar, of a helpful state icon and of a window bar button at rest.");

    public static readonly ColorKey HotbarSlotCellKeyBackground = new(
        "hotbar-slot-cell.key.background",
        "Plate under the key in the upper left corner of a slot of the hotbar, and under the level in the upper left corner and the time left in the lower right corner of a state icon.");

    public static readonly ColorKey HotbarSlotCellBorderArmed = new(
        "hotbar-slot-cell.border.armed",
        "Edge of the slot of the hotbar whose skill is armed.");

    public static readonly ColorKey HotbarSlotCellGlowArmed = new(
        "hotbar-slot-cell.glow.armed",
        "Glow around the slot of the hotbar whose skill is armed.");

    public static readonly ColorKey HotbarSlotCellHighlightArmed = new(
        "hotbar-slot-cell.highlight.armed",
        "Light added to the art of the slot of the hotbar whose skill is armed: the slot multiplies each color channel of the art by 1 plus the channel of this color. Black adds no light.");

    public static readonly ColorKey HotbarSlotCellTintLowSp = new(
        "hotbar-slot-cell.tint.low-sp",
        "Tint over the skill art of a slot of the hotbar when the skill costs more SP than the character has.");

    public static readonly ColorKey WindowBarButtonGlowHover = new(
        "window-bar.button.glow.hover",
        "Glow around a window bar button under the pointer.");

    public static readonly ColorKey StateIconBorderHarmful = new(
        "state-icon.border.harmful",
        "Edge of a harmful state icon, 2 px wide.");

    public static readonly ColorKey StateIconBorderHover = new(
        "state-icon.border.hover",
        "Edge of a state icon of the HUD under the pointer.");

    public static readonly ColorKey StateIconGlowHover = new(
        "state-icon.glow.hover",
        "Glow around a state icon of the HUD under the pointer.");

    public static readonly ColorKey ItemTooltipBackground = new(
        "item-tooltip.background",
        "Background of an item tooltip, of the small tooltip, of the tooltip of a control, and of the tip and the layer list of the big map.");

    public static readonly ColorKey ItemTooltipBorder = new(
        "item-tooltip.border",
        "Border of an item tooltip, of the small tooltip, of the tooltip of a control, and of the tip and the layer list of the big map.");

    public static readonly ColorKey ItemTooltipTextPrimary = new(
        "item-tooltip.text.primary",
        "Main text in an item tooltip, for example a stat row and the level chip. Also the text of the small tooltip, of the tooltip of a control, and of the tip and the layer list of the big map.");

    public static readonly ColorKey ItemTooltipTextSecondary = new(
        "item-tooltip.text.secondary",
        "Second text in an item tooltip, for example the description, a requirement row and the item type chips.");

    public static readonly ColorKey ItemTooltipTextTertiary = new(
        "item-tooltip.text.tertiary",
        "Third text in an item tooltip, for example the type line under the name, an empty socket and the gem level list.");

    public static readonly ColorKey ItemTooltipTextLabel = new(
        "item-tooltip.text.label",
        "Keys in the footer of an item tooltip, for example Trade value. Also the heading of the monster list in the tip of the big map, and the heading and an unchecked box of the layer list.");

    public static readonly ColorKey ItemTooltipTextBonus = new(
        "item-tooltip.text.bonus",
        "Bonus rows in an item tooltip, and a bonus of more than 0 in the character info window.");

    public static readonly ColorKey ItemTooltipTextWarning = new(
        "item-tooltip.text.warning",
        "Warning text in an item tooltip, for example a worn durability and the last day of an item with a time limit.");

    public static readonly ColorKey ItemTooltipTextError = new(
        "item-tooltip.text.error",
        "Error text in an item tooltip, for example a requirement that the character does not meet, an expired item, the Can't chips and the category line of a skill tooltip in the wrong form.");

    public static readonly ColorKey ItemTooltipTextSuccess = new(
        "item-tooltip.text.success",
        "The time left of an item with a time limit, in an item tooltip.");

    public static readonly ColorKey ItemTooltipTextLocked = new(
        "item-tooltip.text.locked",
        "The Locked line at the end of the tooltip of a locked item.");

    public static readonly ColorKey ItemTooltipGemLevelTextCurrent = new(
        "item-tooltip.gem-level.text.current",
        "The current level in the gem level list of a gem tooltip.");

    public static readonly ColorKey ItemTooltipSocketBonus = new(
        "item-tooltip.socket.bonus",
        "Bonus of a gem in a socket, in an item tooltip. The gem name uses the color of the gem.");

    public static readonly ColorKey ItemTooltipSocketRing = new(
        "item-tooltip.socket.ring",
        "Ring of an empty socket in an item tooltip.");

    public static readonly ColorKey BlacksmithWindowSocketRing = new(
        "blacksmith-window.socket.ring",
        "Ring of an empty socket in the change rows of the Blacksmith window.");

    public static readonly ColorKey ItemTooltipDivider = new(
        "item-tooltip.divider",
        "Line above the footer of an item tooltip.");

    public static readonly ColorKey ItemTooltipLevelChipBorder = new(
        "item-tooltip.level-chip.border",
        "Border of the level chip next to the item name.");

    public static readonly ColorKey ItemTooltipItemTypeChipBorder = new(
        "item-tooltip.item-type-chip.border",
        "Border of an item type chip in the tooltip of a gem, for example the chip of a sword that the gem fits into.");

    public static readonly ColorKey ItemTooltipEquippedChipBackground = new(
        "item-tooltip.equipped-chip.background",
        "Background of the Equipped chip at the top of the tooltip of an equipped item.");

    public static readonly ColorKey ItemTooltipEquippedChipText = new(
        "item-tooltip.equipped-chip.text",
        "Text of the Equipped chip at the top of the tooltip of an equipped item.");

    public static readonly ColorKey ItemTooltipRestrictionChipBackground = new(
        "item-tooltip.restriction-chip.background",
        "Background of a Can't chip in an item tooltip, for example Can't trade. Its text uses item-tooltip.text.error.");

    public static readonly ColorKey RarityWhite = new(
        "data.rarity.white",
        "Name of a common item in its tooltip and on the ground, the name of a blocked bag slot, and the name of the product that the craft window made.");

    public static readonly ColorKey RarityGrey = new(
        "data.rarity.grey",
        "Name of an item of the lowest rarity in its tooltip and on the ground.");

    public static readonly ColorKey RarityGreen = new(
        "data.rarity.green",
        "Name of a green rarity item in its tooltip and on the ground, and the mark on its item cell.");

    public static readonly ColorKey RarityPurple = new(
        "data.rarity.purple",
        "Name of a purple rarity item in its tooltip and on the ground, and the mark on its item cell.");

    public static readonly ColorKey RarityRedOrange = new(
        "data.rarity.red-orange",
        "Name of a red-orange rarity item in its tooltip and on the ground, and the mark on its item cell.");

    public static readonly ColorKey RarityGold = new(
        "data.rarity.gold",
        "Name of a gold rarity item in its tooltip and on the ground, and the mark on its item cell.");

    public static readonly ColorKey QuestItem = new(
        "data.quest-item",
        "Name of a quest item in its tooltip and on the ground.");

    public static readonly ColorKey CardBackground = new(
        "card.background",
        "Background of a card on the HUD, for example the quest card, and of a ship row in the launch list.");

    public static readonly ColorKey CardBackgroundCompleted = new(
        "card.background.completed",
        "Background of a card in the completed tone, for example a quest card of a quest that is ready to turn in.");

    public static readonly ColorKey CardBorderCompleted = new(
        "card.border.completed",
        "Border of a card in the completed tone.");

    public static readonly ColorKey CardTextCompleted = new(
        "card.text.completed",
        "Title and status text of a card in the completed tone.");

    public static readonly ColorKey CardBackgroundFailed = new(
        "card.background.failed",
        "Background of a card in the failed tone, for example a quest card of a quest that failed.");

    public static readonly ColorKey CardBorderFailed = new(
        "card.border.failed",
        "Border of a card in the failed tone.");

    public static readonly ColorKey CardTextFailed = new(
        "card.text.failed",
        "Title and status text of a card in the failed tone.");

    public static readonly ColorKey ObjectiveListTextFlash = new(
        "objective-list.text.flash",
        "Count of a quest objective that just made progress, at the start of its flash.");

    public static readonly ColorKey ObjectiveListBackgroundFlash = new(
        "objective-list.background.flash",
        "Right end of the background behind a quest objective that just made progress, at the start of its flash. The background goes from clear at the left end to this colour.");

    public static readonly ColorKey FairyStamina = new(
        "data.fairy.stamina",
        "Stamina bar of the fairy in the HUD, and the stamina row in the tooltip of a fairy.");

    public static readonly ColorKey FairyGrowth = new(
        "data.fairy.growth",
        "Growth bar of the fairy in the HUD, and the growth row in the tooltip of a fairy while the growth is not full.");

    public static readonly ColorKey FairyGrowthFull = new(
        "data.fairy.growth.full",
        "Growth bar and background of the fairy in the HUD when growth is full, and the growth row in the tooltip of a fairy.");

    public static readonly ColorKey ZoneSafe = new(
        "data.zone.safe",
        "Lines of the zone banner for a safe zone.");

    public static readonly ColorKey ZoneBattle = new(
        "data.zone.battle",
        "Lines of the zone banner for a battle zone.");

    public static readonly ColorKey ZoneCity = new(
        "data.zone.city",
        "City zone type word on the loading screen.");

    public static readonly ColorKey ZoneField = new(
        "data.zone.field",
        "Field zone type word on the loading screen.");

    public static readonly ColorKey LoadingBackground = new(
        "loading.background",
        "Background of the loading screen.");

    public static readonly ColorKey LoadingBarTrack = new(
        "loading.bar.track",
        "Empty part of the progress bar on the loading screen, of the forge progress line of the Blacksmith window, and of the run line and the Cooking bar of the craft window.");

    public static readonly ColorKey LoadingBarFill = new(
        "loading.bar.fill",
        "Filled part of the progress bar on the loading screen, of the forge progress line of the Blacksmith window, and of the run line and the Cooking bar of the craft window, and the diamond that pulses on the loading screen and in the busy indicator, with its glow.");

    public static readonly ColorKey LoadingBarFillFailed = new(
        "loading.bar.fill.failed",
        "Filled part of the progress bar when the loading fails.");

    public static readonly ColorKey LoadingTextStage = new(
        "loading.text.stage",
        "Name of the loading stage under the progress bar, for example Loading models.");

    public static readonly ColorKey LoadingTextZone = new(
        "loading.text.zone",
        "Base color of the zone type word on the loading screen. The City and Field words use the data.zone colors.");

    public static readonly ColorKey ZoneBannerBackground = new(
        "zone-banner.background",
        "Background of the zone banner, the band with the zone name that shows after a map loads. The band fades out at both ends.");

    public static readonly ColorKey MinimapHalo = new(
        "minimap.halo",
        "Light line around the white ring of the minimap.");

    public static readonly ColorKey MapWater = new(
        "map.water",
        "Color of the minimap and the big map where they have no image, for example a map that has no baked images.");

    public static readonly ColorKey MapMarkerPlayer = new(
        "map-marker.player",
        "Arrow of the player on the minimap and the big map.");

    public static readonly ColorKey MapMarkerCameraCone = new(
        "map-marker.camera-cone",
        "Fill of the camera cone at the player arrow on the minimap, which shows which way the screen faces. The fill is even near the arrow and fades out over the outer part.");

    public static readonly ColorKey MapMarkerOutline = new(
        "map-marker.outline",
        "Dark ring around the dots, the walk target and its center dot, and the edge of the player arrow on the minimap and the big map, and the outline of the area names on the big map.");

    public static readonly ColorKey MapMarkerParty = new(
        "map-marker.party",
        "Dot of a party member on the minimap and the big map.");

    public static readonly ColorKey MapMarkerOtherPlayer = new(
        "map-marker.other-player",
        "Dot of a player or a player ship on the minimap and the big map, when the player is not in the party.");

    public static readonly ColorKey MapMarkerMonster = new(
        "map-marker.monster",
        "Dot of a monster on the minimap and the big map.");

    public static readonly ColorKey MapMarkerPet = new(
        "map-marker.pet",
        "Dot of a pet on the minimap and the big map.");

    public static readonly ColorKey MapMarkerResource = new(
        "map-marker.resource",
        "Dot of a resource on the minimap and the big map, for example a tree, a mine or a fish school.");

    public static readonly ColorKey MapMarkerSideSame = new(
        "map-marker.side.same",
        "Dot of a player of the same side in a side fight, on the minimap and the big map.");

    public static readonly ColorKey MapMarkerSideEnemy = new(
        "map-marker.side.enemy",
        "Dot of a player of the other side in a side fight, on the minimap and the big map.");

    public static readonly ColorKey MapMarkerWalkTarget = new(
        "map-marker.walk-target",
        "Ring at the target of the walk on the minimap and the big map, and the light ring around the dot of a party member.");

    public static readonly ColorKey MapMarkerQuest = new(
        "map-marker.quest",
        "Diamond at a place of a quest on the minimap and the big map.");

    public static readonly ColorKey MapMarkerNpcBackground = new(
        "map-marker.npc.background",
        "Disc of the icon of an NPC that the client does not have, on the big map.");

    public static readonly ColorKey MapMarkerNpcRing = new(
        "map-marker.npc.ring",
        "Ring around the disc of the icon of an NPC that the client does not have, on the big map.");

    public static readonly ColorKey MapMarkerNpcGeneric = new(
        "map-marker.npc.generic",
        "Dot in the centre of the icon of an NPC that the client does not have, on the big map.");

    public static readonly ColorKey AreaMarkerEdgeHarmful = new(
        "area-marker.edge.harmful",
        "Edge of the area marker on the ground under the pointer, while a harmful area skill is armed.");

    public static readonly ColorKey AreaMarkerFillHarmful = new(
        "area-marker.fill.harmful",
        "Fill of the area marker on the ground under the pointer, while a harmful area skill is armed.");

    public static readonly ColorKey AreaMarkerEdgeHelpful = new(
        "area-marker.edge.helpful",
        "Edge of the area marker on the ground under the pointer, while a helpful area skill is armed.");

    public static readonly ColorKey AreaMarkerFillHelpful = new(
        "area-marker.fill.helpful",
        "Fill of the area marker on the ground under the pointer, while a helpful area skill is armed.");

    public static readonly ColorKey ToastBackground = new(
        "toast.background",
        "Background of a toast, the short message at the top of the screen.");

    public static readonly ColorKey ToastBorder = new(
        "toast.border",
        "Border of a toast.");

    public static readonly ColorKey ToastText = new(
        "toast.text",
        "Text of a toast.");

    public static readonly ColorKey ChatBackground = new(
        "chat.background",
        "Background of the chat panel at the lower left of the HUD: the tab row and the messages while the panel is active, and the input row at all times.");

    public static readonly ColorKey ChatBorder = new(
        "chat.border",
        "Border of the chat panel, the line under its tab row, the line over its input row, and the border of its input and its send channel button.");

    public static readonly ColorKey ChatTabText = new(
        "chat.tab.text",
        "Name of a tab of the chat panel that is not selected.");

    public static readonly ColorKey ChatTabTextSelected = new(
        "chat.tab.text.selected",
        "Name of the selected tab of the chat panel, and of a tab under the pointer.");

    public static readonly ColorKey ChatTabIndicator = new(
        "chat.tab.indicator",
        "Line under the selected tab of the chat panel.");

    public static readonly ColorKey ChatInputBackground = new(
        "chat.input.background",
        "Background of the input of the chat panel.");

    public static readonly ColorKey ChatInputBorderFocus = new(
        "chat.input.border.focus",
        "Border of the input of the chat panel while it has focus.");

    public static readonly ColorKey ChatTextShadow = new(
        "chat.text.shadow",
        "Shadow of the text of the messages of the chat panel.");

    public static readonly ColorKey ChatIcon = new(
        "chat.icon",
        "The icon buttons at the right end of the input row of the chat panel.");

    public static readonly ColorKey ChatIconHover = new(
        "chat.icon.hover",
        "An icon button of the input row of the chat panel under the pointer.");

    public static readonly ColorKey ChatGridCellBackgroundHover = new(
        "chat.grid.cell.background.hover",
        "Fill of a cell of a picker grid of the chat input row, for example the emoticon grid, under the pointer.");

    public static readonly ColorKey ChatGridCellBackgroundPressed = new(
        "chat.grid.cell.background.pressed",
        "Fill of a cell of a picker grid of the chat input row while it is pressed.");

    public static readonly ColorKey ChatHighlightBackground = new(
        "chat.highlight.background",
        "Background of a message of the chat panel that holds the own name as a full word.");

    public static readonly ColorKey ChatTabUnread = new(
        "chat.tab.unread",
        "Dot after the name of a tab of the chat panel that has unread messages.");

    public static readonly ColorKey ChatPrefixBackgroundParty = new(
        "chat.prefix.background.party",
        "Fill of the send channel button of the chat panel while the Party prefix is at the start of the input.");

    public static readonly ColorKey ChatPrefixBackgroundGuild = new(
        "chat.prefix.background.guild",
        "Fill of the send channel button of the chat panel while the Guild prefix is at the start of the input.");

    public static readonly ColorKey ChatPrefixBackgroundWorld = new(
        "chat.prefix.background.world",
        "Fill of the send channel button of the chat panel while the World prefix is at the start of the input.");

    public static readonly ColorKey ChatPrefixBackgroundTrade = new(
        "chat.prefix.background.trade",
        "Fill of the send channel button of the chat panel while the Trade prefix is at the start of the input.");

    public static readonly ColorKey ChatPrefixBackgroundPrivateMessage = new(
        "chat.prefix.background.pm",
        "Fill of the send channel button of the chat panel while an @name prefix is at the start of the input.");

    public static readonly ColorKey ChatLocal = new(
        "data.chat.local",
        "A Local message of the chat panel with its tag and its speaker name, the send channel button and its list item for Local, and the typed text of the chat input while the send channel is Local.");

    public static readonly ColorKey ChatParty = new(
        "data.chat.party",
        "A Party message of the chat panel with its tag and its sender name, the send channel button, its border under the prefix and its list item for Party, and the typed text of the chat input while the send channel is Party.");

    public static readonly ColorKey ChatGuild = new(
        "data.chat.guild",
        "A Guild message of the chat panel with its tag and its sender name, the send channel button, its border under the prefix and its list item for Guild, and the typed text of the chat input while the send channel is Guild.");

    public static readonly ColorKey ChatWorld = new(
        "data.chat.world",
        "A World message of the chat panel with its tag and its sender name, the send channel button, its border under the prefix and its list item for World, and the typed text of the chat input while the send channel is World.");

    public static readonly ColorKey ChatTrade = new(
        "data.chat.trade",
        "A Trade message of the chat panel with its tag and its sender name, the send channel button, its border under the prefix and its list item for Trade, and the typed text of the chat input while the send channel is Trade.");

    public static readonly ColorKey ChatPrivateMessage = new(
        "data.chat.pm",
        "A private message of the chat panel with its tag and its names, the send channel button with the player name and its border under an @name prefix, and the typed text of the chat input while the send target is a player.");

    public static readonly ColorKey ChatSystem = new(
        "data.chat.system",
        "A system message of the chat panel with its tag.");

    public static readonly ColorKey ScrollLineBackground = new(
        "scroll-line.background",
        "Background of the scroll line, the plate at the top centre of the world screen where a scroll text from the server moves.");

    public static readonly ColorKey ScrollLineText = new(
        "scroll-line.text",
        "The scroll text that moves through the scroll line.");

    public static readonly ColorKey BroadcastBoxBackground = new(
        "broadcast-box.background",
        "Background of the broadcast box, the box under the scroll line with a broadcast from a GM or a server script.");

    public static readonly ColorKey BroadcastBoxBorder = new(
        "broadcast-box.border",
        "Border of the broadcast box.");

    public static readonly ColorKey BroadcastBoxText = new(
        "broadcast-box.text",
        "Text of a broadcast in the broadcast box.");

    public static readonly ColorKey BroadcastBoxTimer = new(
        "broadcast-box.timer",
        "Line at the bottom edge of the broadcast box that gets shorter during the time that the box stays.");

    public static readonly ColorKey DebugFpsOutline = new(
        "debug.fps.outline",
        "Outline of the frame rate text in the debug overlay.");

    public static readonly FontKey Body = new(
        "body",
        "Body text, window titles, field text and the text of buttons in popups and windows. A wider face can overflow fixed slots.",
        [FontWeight.Regular, FontWeight.Medium, FontWeight.SemiBold, FontWeight.Bold]);

    public static readonly FontKey Mono = new(
        "mono",
        "Codes and numbers that must line up, for example the error code under a popup message. A wider face can overflow fixed slots.",
        [FontWeight.Regular, FontWeight.Medium, FontWeight.SemiBold, FontWeight.Bold]);

    public static readonly FontKey Caps = new(
        "caps",
        "Upper-case words, for example the buttons, menu items and field labels on a scene. A wider face can overflow fixed slots.",
        [FontWeight.SemiBold, FontWeight.Bold]);

    public static readonly FontKey Display = new(
        "display",
        "The wordmark, the titles of scene steps, for example Security code, and the destination name on the loading screen. A wider face can overflow fixed slots.",
        [FontWeight.Bold, FontWeight.ExtraBold]);

    public static readonly ShapeKey ToastRadius = new(
        "radius.toast",
        "Corner radius of a toast, in pixels. A value larger than half the height gives fully round ends.");

    public static readonly ShapeKey ButtonRadius = new(
        "radius.button",
        "Corner radius of buttons, in pixels. A value larger than half the height gives fully round ends.");

    public static readonly ShapeKey ControlRadius = new(
        "radius.control",
        "Corner radius of plain buttons, check boxes, fields and their focus rings, in pixels.");

    public static readonly ShapeKey WindowRadius = new(
        "radius.window",
        "Corner radius of windows and popups, and of the character preview in the inventory, in pixels.");

    public static readonly ShapeKey ItemCellRadius = new(
        "radius.item-cell",
        "Corner radius of item cells, skill icon cells, the slots of the hotbar and their key plates, state icons, the toggle frame, the page sign of the main bar, the window bar buttons and the rarity mark on a cell, in pixels. The focus ring around a cell under a dragged item adds the focus ring width.");

    public static readonly ShapeKey ItemTooltipRadius = new(
        "radius.item-tooltip",
        "Corner radius of item tooltips, of the small tooltip, of the tooltip of a control, and of the tip and the layer list of the big map, in pixels.");

    public static readonly ShapeKey ItemTooltipChipRadius = new(
        "radius.item-tooltip.chip",
        "Corner radius of the chips in an item tooltip and of the fill of the current gem level, in pixels.");

    public static readonly ShapeKey RowRadius = new(
        "radius.row",
        "Corner radius of list rows, the delete question under a row, the action row at the end of a list, the search field and the model panel in character creation, in pixels.");

    public static readonly ShapeKey RowButtonRadius = new(
        "radius.row-button",
        "Corner radius of the icon buttons in a list row and their focus rings, in pixels.");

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
        "Offset and size of the shadow under windows and under popups that do not block the screen, for example the inventory or a confirm popup, in pixels.");

    public static readonly ShadowKey ModalShadow = new(
        "shadow.modal",
        "Offset and size of the shadow under a popup that blocks the screen, for example a message popup, in pixels.");
        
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
        "Drag in progress, also a window that moves with the pointer.");

    public static readonly CursorStateKey CursorVertical = new(
        "vertical",
        "Vertical drag handle.");

    public static readonly CursorStateKey CursorHorizontal = new(
        "horizontal",
        "Horizontal resize handle, for example the right edge of the big map. The converter turns the vertical cursor by 90 degrees.");

    public static readonly CursorStateKey CursorForwardDiagonal = new(
        "forward-diagonal",
        "Resize handle from the top left to the bottom right, for example the lower right corner of the big map. The converter turns the vertical cursor by 45 degrees.");

    public static readonly CursorStateKey CursorBackwardDiagonal = new(
        "backward-diagonal",
        "Resize handle from the bottom left to the top right. The converter turns the vertical cursor by -45 degrees.");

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

    public static readonly ShadowKey SceneTextShadow = new(
        "shadow.scene-text",
        "Offset and outline size of the shadow under large text on scenes, in pixels.");

    public static readonly ShadowKey SceneTextSmallShadow = new(
        "shadow.scene-text.small",
        "Offset and outline size of the shadow under small text on scenes, in pixels.");

    public static readonly ShadowKey DropdownShadow = new(
        "shadow.dropdown",
        "Offset and size of the shadow under a dropdown menu, in pixels.");

    public static readonly ShadowKey SelectionMarkShadow = new(
        "shadow.selection-mark",
        "Offset and size of the glow around the selection mark of a menu item, in pixels.");

    public static readonly ShadowKey HudInviteShadow = new(
        "shadow.hud-invite",
        "Offset and size of the shadow under an invite card, in pixels.");

    public static readonly ShadowKey HudPortraitShadow = new(
        "shadow.hud-portrait",
        "Offset and size of the shadow around the portrait of the player frame, in pixels.");

    public static readonly ShadowKey HudPartyPortraitShadow = new(
        "shadow.hud-portrait.party",
        "Offset and size of the shadow around the portrait of a party frame, in pixels.");

    public static readonly ShadowKey ItemCellCountShadow = new(
        "shadow.item-cell.count",
        "Offset and outline size of the shadow under the stack count of an item cell and of an item slot of the hotbar, and under the key of a slot of the hotbar, in pixels.");

    public static readonly IReadOnlyList<ThemeKey> All =
    [
        Ink, SurfaceWindow, SurfaceField, SurfaceRaised, Shadow, BorderFaint, BorderNormal, BorderStrong, StatusError, StatusWarning, StatusSuccess,
        OverlayInk, OverlayShade, OverlayAccent, OverlayDanger,
        TextPrimary, TextSecondary, TextDisabled, TextLabel, TextPlaceholder,
        TextOnAccent, TextOnAccentDisabled, TextOnDestructive, TextOnDestructiveDisabled,
        AccentNormal, AccentHover, AccentDisabled, AccentText, HighlightNormal, SceneHighlightNormal,
        DestructiveNormal, DestructiveHover, DestructiveDisabled,
        ControlBackgroundHover, ControlBorder, ControlBorderHover, ControlBorderDisabled,
        ControlTextDisabled, ControlIcon, ControlChecked,
        ButtonBackground, ButtonBackgroundHover, ButtonBackgroundDisabled,
        ButtonBorder, ButtonBorderHover, ButtonBorderDisabled,
        FieldBackground, FieldBackgroundReadOnly, FieldBorder, FieldBorderReadOnly, FieldSelection,
        ScrollBarTrack, ScrollBarThumb, ScrollBarThumbHover, ScrollBarThumbPressed,
        SliderTrack, SliderFill, SliderThumb, SliderThumbDisabled, SliderTick,
        WindowBackground, WindowBorder, WindowHeaderBackground, WindowHeaderBorder, WindowDivider,
        WindowShadowColor, ModalShadowColor, Scrim,
        FocusRing, RaisedShadowColor,
        ControlBackgroundToggled, DropdownBackground, DropdownBorder, DropdownShadowColor,
        SceneTextPrimary, SceneAccentText, SceneTextSecondary, SceneTextTertiary, SceneTextPlaceholder, SceneTextDisabled,
        SceneFieldTextReadOnly, SceneDestructiveText, SceneControlBackgroundHover,
        SceneDestructiveBackground, SceneDestructiveBackgroundHover, SceneDestructiveBorder,
        SceneFieldBackground, SceneFieldBorder,
        SceneRowBackground, SceneRowBackgroundSelected, SceneRowBorder, SceneRowBorderSelected, SceneRowBorderDashed,
        SceneScrollBarThumb, SceneScrollBarThumbHover, SceneScrollBarThumbPressed,
        SelectionMarkShadowColor,
        SceneTextError, SceneScrim, SceneHeaderDivider, SceneServerLineText,
        SceneFormBackground, SceneFormBorder, SceneFormFieldBackground, SceneFormFieldBorder,
        SceneStandNameplateBackground, SceneStandNameplateBackgroundSelected, SceneStandNameplateBackgroundFaded,
        SceneStandNameplateBorder, SceneStandNameplateBorderSelected, SceneStandNameplateBorderFaded,
        SceneAccentRing, SceneRoundButtonBorder, SceneCharacterDescriptionRowDivider,
        SceneTextShadowColor, SceneTextSmallShadowColor,
        WorldTextTeam, WorldTextNpc, WorldTextEnemy, WorldTextOutline, WorldBarBackground, WorldBarBorder, WorldResource,
        GroundMarkHarmful, GroundMarkHelpful, GroundMarkHelpfulStrong, AttackSignRingHarmful, AttackSignRingHelpful, AttackSignRingResource, FollowRingEdge, SkillRangeIndicatorEdge, SkillRangeIndicatorFill, SkillRangeIndicatorWalkLine,
        HpHigh, HpMiddle, HpLow, LevelHighest, LevelHigher, LevelHigh, LevelLow, LevelLower, LevelLowest,
        HudText, HudTextShadow, HudTextDead, HudJobText, HudVitalsText, HudVitalsTextMaximum, HudLevelText,
        HudBorder, HudTipBackground, HudTipKeyText, HudFrameBackground, HudAccent, HudAccentHover, HudAccentText, HudShadow,
        HudPortraitBackground, HudPortraitBorder, HudPortraitBackgroundDead, HudPortraitBorderDead, HudPortraitHalo,
        HudPortraitHaloLeader,
        HudBarTrack, HudBarTrackExperience, HudBarHighlight, HudFairyOrbInner, HudFairyOrbOuter, HudFairyOrbRing,
        HudInviteBackground, HudInviteBorder, HudInviteStrip, HudInviteTextPrimary, HudInviteTextSecondary, HudInviteTextTertiary,
        HudInviteDeclineText, HudInviteDeclineBackgroundHover, HudInviteMeterFill, HudInviteMeterBackground,
        FightInviteWindowTimerTrack, FightInviteWindowTimerFill, FightInviteWindowLevelBackground,
        HudBarTrail, Sp, Experience,
        TextTertiary, TextMarkupNpc, TextMarkupPlace, TextMarkupItem, TextMarkupTarget, TextMarkupMuted, TextLink,
        InventoryCharacterPreviewBackground, InventoryDivider, InventoryTabIndicator,
        BagUnlockFormBackground, BagUnlockFormBorder, DeathWindowNoticeBackground, DeathWindowNoticeBorder,
        LaunchListThumbnailBackground,
        ItemCellBackground, ItemCellBorder, ItemCellSlotIcon, ItemCellOverlayBlocked, ItemCellCooldownBackground, ItemCellCountText,
        ItemCellCountShadowColor, ItemCellTintFaded, ItemCellIconDisabled, ToggleFrameCorner, ToggleFrameCornerShadow,
        HotbarSlotCellBackground, HotbarSlotCellBorder, HotbarSlotCellKeyBackground, HotbarSlotCellBorderArmed,
        HotbarSlotCellGlowArmed, HotbarSlotCellHighlightArmed, HotbarSlotCellTintLowSp,
        WindowBarButtonGlowHover,
        StateIconBorderHarmful, StateIconBorderHover, StateIconGlowHover,
        ItemTooltipBackground, ItemTooltipBorder,
        ItemTooltipTextPrimary, ItemTooltipTextSecondary, ItemTooltipTextTertiary, ItemTooltipTextLabel,
        ItemTooltipTextBonus, ItemTooltipTextWarning, ItemTooltipTextError, ItemTooltipTextSuccess,
        ItemTooltipTextLocked, ItemTooltipGemLevelTextCurrent, ItemTooltipSocketBonus, ItemTooltipSocketRing,
        BlacksmithWindowSocketRing, ItemTooltipDivider, ItemTooltipLevelChipBorder, ItemTooltipItemTypeChipBorder,
        ItemTooltipEquippedChipBackground, ItemTooltipEquippedChipText, ItemTooltipRestrictionChipBackground,
        RarityWhite, RarityGrey, RarityGreen, RarityPurple, RarityRedOrange, RarityGold, QuestItem,
        CardBackground, CardBackgroundCompleted, CardBorderCompleted, CardTextCompleted,
        CardBackgroundFailed, CardBorderFailed, CardTextFailed, ObjectiveListTextFlash, ObjectiveListBackgroundFlash,
        FairyStamina, FairyGrowth, FairyGrowthFull,
        ZoneSafe, ZoneBattle, ZoneCity, ZoneField,
        LoadingBackground, LoadingBarTrack, LoadingBarFill, LoadingBarFillFailed, LoadingTextStage,
        LoadingTextZone, ZoneBannerBackground, MinimapHalo, MapWater, MapMarkerPlayer, MapMarkerCameraCone, MapMarkerOutline,
        MapMarkerParty, MapMarkerOtherPlayer, MapMarkerMonster, MapMarkerPet, MapMarkerResource, MapMarkerSideSame,
        MapMarkerSideEnemy, MapMarkerWalkTarget, MapMarkerQuest, MapMarkerNpcBackground, MapMarkerNpcRing, MapMarkerNpcGeneric,
        AreaMarkerEdgeHarmful, AreaMarkerFillHarmful, AreaMarkerEdgeHelpful, AreaMarkerFillHelpful,
        ToastBackground, ToastBorder, ToastText,
        ChatBackground, ChatBorder, ChatTabText, ChatTabTextSelected, ChatTabIndicator, ChatInputBackground, ChatInputBorderFocus, ChatTextShadow, ChatIcon, ChatIconHover,
        ChatGridCellBackgroundHover, ChatGridCellBackgroundPressed,
        ChatHighlightBackground, ChatTabUnread, ChatPrefixBackgroundParty, ChatPrefixBackgroundGuild,
        ChatPrefixBackgroundWorld, ChatPrefixBackgroundTrade, ChatPrefixBackgroundPrivateMessage, ChatLocal, ChatParty,
        ChatGuild, ChatWorld, ChatTrade, ChatPrivateMessage, ChatSystem, ScrollLineBackground, ScrollLineText, BroadcastBoxBackground,
        BroadcastBoxBorder, BroadcastBoxText, BroadcastBoxTimer, DebugFpsOutline,
        Body, Mono, Caps, Display,
        ToastRadius, ButtonRadius, ControlRadius, RowRadius, RowButtonRadius, WindowRadius, ScrollBarRadius, ItemCellRadius,
        ItemTooltipRadius, ItemTooltipChipRadius, BorderWidth, FocusRingWidth,
        RaisedShadow, WindowShadow, ModalShadow, DropdownShadow, SelectionMarkShadow,
        HudInviteShadow, HudPortraitShadow, HudPartyPortraitShadow, SceneTextShadow,
        SceneTextSmallShadow, ItemCellCountShadow,
        CursorNormal, CursorActive, CursorClick, CursorDrag, CursorVertical, CursorWait, CursorForbid,
        CursorAttack, CursorSkill, CursorLand, CursorBoard, CursorPick, CursorCamera, CursorChat, CursorPlayer,
        CursorHide, CursorSearch, CursorBlock, CursorRepair, CursorFeed, CursorHorizontal, CursorForwardDiagonal,
        CursorBackwardDiagonal
    ];

    public static readonly IReadOnlyDictionary<string, ThemeKey> ByName = All.ToDictionary(key => key.Name);
}
