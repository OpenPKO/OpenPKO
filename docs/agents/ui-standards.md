# UI standards

The Standards axis of a code review applies these standards to UI code, in addition to `standards.md`. The words DO,
AVOID and PREFER have the meanings that `standards.md` gives.

## Components

**DO** put a component in `src/Top.Client/UI` only when it is a building block that any feature can use, for example
a window frame, a popup, a button or a field. A component that belongs to the screens of one feature goes in that
feature's folder, with its style class. This applies when its shape is generic, for example `ListActionRow` in the
main menu, and when another feature also uses it, for example `ServerLine`, which the lobby uses from the main menu.
**DO** give each component one style class, named `<Component>Style`. The class holds the build method and the name
constants of its variations. Code selects a variation through these constants, never through a text literal.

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

**DO** name a theme key `<part>.<role>[.<state>]`, for example `button.background.hover`. Data colours start with
`data.`. All keys of one component share its part prefix.
**DO** start a key for scenes with `scene.`, then use the same words as the key for windows, for example
`scene.text.primary` next to `text.primary`, `scene.field.border` next to `field.border`.
**DO** put the state last: `scene.row.border.selected`, not `scene.selection.border`.
**DO** give a new colour key a value in the base theme (`Themes/base/theme.json`), usually a reference to the role key
that it shows, for example `control.border.hover` to `mix({ink}, {surface.window}, 0.26)`, and give no value for it in
Navy. Give a value in Navy only when the design colour is different from every role. Each key that Navy must give is
one more key for each theme author.

## Names in general

**DO** use the words that existing names for the same item use. Before you add a name, read the registry
(`ThemeRegistry.cs`) and the sibling style classes. One item has one name in the variation, the key, the class and
the description.
