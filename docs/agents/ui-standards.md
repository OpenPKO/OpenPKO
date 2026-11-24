# UI standards

The Standards axis of a code review applies these standards to UI code, in addition to `standards.md`. The words DO,
AVOID and PREFER have the meanings that `standards.md` gives.

## Components

**DO** put a component in `src/Top.Client/UI` only when it is a building block that any feature can use, for example
a window frame, a popup, a button or a field. A component that belongs to the screens of one feature goes in that
feature's folder, with its style class. This applies when its shape is generic, for example `ListActionRow` in the
main menu, and when another feature also uses it, for example `ServerLine`, which the lobby uses from the main menu.
**DO** give each group of variations with one base name one style class, named `<Group>Style`, for example
`ButtonStyle` for `PrimaryButton` and `GhostButton`. The class holds the build method, the name constants of its
variations and the name constants of its custom theme items. A component that only uses variations that exist has no
style class.
**DO** add the build method of each style class to `StyleCatalog`. Only a style class has a name that ends in `Style`.
Give a helper a different name, for example `FocusRing`, `ButtonStates` or `StyleBoxFactory`.
**DO** select a variation in code through its constant, never through a text literal. A scene names a variation as
text, and `SceneVariationTests` fails when a theme does not have that variation.
**DO** read a custom theme item through the name constant on its style class, for example
`ItemCellStyle.SlotIconColorName`. Do not write the item name as text in the component.
**DO** make a control over the world stop the mouse clicks on it, or a click on it moves the character. A `top_level`
popup does not stop a click through its mouse filter, so it calls `AcceptEvent` for each mouse button in `_GuiInput`.
When it closes on a click outside it, it marks that click as handled when no control is under the pointer
(`GuiGetHoveredControl` is null), so that the click that closes it does not move the character.

## Spacing

**DO** set the gap between the children of a container (`separation`, `h_separation`, `v_separation`) and the
padding of a `MarginContainer` (`margin_*`) in the scene with `theme_override_constants`, or in the code that creates
the container. A style class never sets these items on a container.
**DO** keep a gap inside one control in its style class, for example the `h_separation` of a `CheckBox` between its
box and its text.

## Style variations

**DO** name a variation for the default surface (windows and popups) with no surface prefix, for example
`PrimaryButton`, `DropdownMenu`, `CodeField`. A variation for scenes starts with `Scene`, for example
`SceneMenuItem`, `SceneField`.
**DO** name a derived variation as its surface, role or state, then the full name of its base, for example
`ScenePrimaryButton` from `PrimaryButton`, `DestructiveSceneAction` from `SceneAction`, `ToggledIconCaptionButton`
from `IconCaptionButton`.
**DO** use the role and state words that the theme already uses: `Primary`, `Secondary`, `Destructive`, `Ghost`,
`Toggled`. AVOID `Danger`, `Quiet`, `Active` and other words for these meanings.
**DO** name a part of a component by its function, not by its shape, for example `ListRowSelectedMark`, not
`ListRowDiamond`.

## Theme keys

**DO** name a theme key `<part>.<role>[.<state>]`, for example `button.background.hover`. Data colors start with
`data.`. All keys of one component share its part prefix.
**DO** start a key for scenes with `scene.`, then use the same words as the key for windows, for example
`scene.text.primary` next to `text.primary`, `scene.field.border` next to `field.border`.
**DO** put the state last: `scene.row.border.selected`, not `scene.selection.border`.
**DO** keep the description of a key in `ThemeRegistry.cs` the same as its use. When a component stops using a key or
uses it for a different part, change the description in the same change.
**DO** give a new color key a value in the base theme (`Themes/base/theme.json`), usually a reference to the role key
that it shows, for example `control.border.hover` to `mix({ink}, {surface.window}, 0.26)`, and give no value for it in
Navy. Give a value in Navy only when the design color is different from every role. Each key that Navy must give is
one more key for each theme author.

## Names in general

**DO** use the words that existing names for the same item use. Before you add a name, read the registry
(`ThemeRegistry.cs`) and the sibling style classes. One item has one name in the variation, the key, the class and
the description.
