# Cursors

The client shows legacy cursor art. Read this document when you add world hover, a click interaction, an NPC action or
a UI drag. Connect the cursor of your feature when you implement the feature, and change its status in the table.

## How to connect a cursor

- **World hover** (a feature that reacts to the mouse over the world): call `WorldCursorService.SetCursor(WorldCursor.X)` in
  each frame in which the cursor applies. The service clears the value after each frame. If your feature stops calling
  `Show`, the cursor goes back to `normal`.
- **Held action** (a cursor that stays while a button is held, for example the camera turn): call
  `WorldCursorService.Hold(WorldCursor.X)` in each frame in which the action is held, and `Release()` when it ends.
  Call `Release()` only one time, at the end of your own hold. The service has one hold for all features: a release in
  each frame with no hold clears the hold of a different feature. `FollowCamera` is the example.
- **UI control**: set `MouseDefaultCursorShape` of the control, or `Input.SetDefaultCursorShape`. `CursorSkin` gives
  the legacy art to each shape in `CursorKeyResolver.KeysByShape`. Do not call `WorldCursorService` for the UI.
- **Priority** (`CursorKeyResolver.Resolve`): a held action, then the UI control under the mouse, then wait, then a world
  hover (only when no UI control is under the mouse), then `normal`. Wait wins over a world hover. The legacy order is
  the opposite, because input is blocked while the client waits.
- **A new key**: add it to `CursorKey`, to `ThemeRegistry` (a cursor key with a description and an optional fallback) and to the `cursors` group of `Themes/base/theme.json`. A key without art in a theme
  shows `normal`. Add a `WorldCursor` value with a `<summary>` that names the legacy trigger.

Legacy references are in `sources/Client/src/` of the reference repo. `WorldScene.cpp` has the world hover code.
`UICursor.h` and `UIRender.cpp` (`CCursor::Init`) have the cursor states and the file list. The art of a world cursor
replaces the art of the default Godot shape while no UI control is under the mouse.

`CharacterPicker.Pick` skips dead characters, so the cursor comes from what is behind them. An armed skill first looks
for its own targets with `CharacterPicker.PickTarget`, so a revive skill finds a dead player.

With no armed skill, no stall sign under the mouse and no state restriction that stops the walk, the hover and the click
of `PlayerController` check the world under the mouse in this order. The first match wins:

1. A monster, while Alt is held.
2. A character that the player can attack (`PlayerAttack.CanAttack`), if the scene event under the mouse is a portal
   (`SceneEventSpot.IsPortal`).
3. A scene event.
4. A ground item.
5. A character.
6. A posture object.

`PlayerController.PickPointerCandidates` applies 2 and gives the candidates of 3 to 5. Each caller must check them in
this order. Use it for a new hover or click, so that the cursor shows what the click does. A scene event that the
player cannot use shows `forbid`, but the click goes to what is behind it. The original reacts only to the name label
of a portal. The box around the portal is easier to click (user decision).

## Cursor table

| Key | Source file | Legacy trigger (reference file and line) | Godot use | Status |
| --- | --- | --- | --- | --- |
| `normal` | `normal.ani` | Default state (`UIRender.cpp:1328`, `NetProtocol.cpp:337`) | Shapes Arrow, Cross, Help | connected |
| `active` | `mouseon.ani` | Link or button hover (`UIMemo.cpp:1548`); chair or wall in the world (`WorldScene.cpp:1032`, `WorldScene.cpp:1037`) | Shape PointingHand. `WorldCursor.Active`, shown by `PlayerController` while `PostureObjectPicker` finds a posture object under the mouse, and while the mouse is on a stall sign (`NameplateLayer.FindStallSign`) | connected |
| `click` | `mouseclick.ani` | Mission text in a memo (`UIMemo.cpp:455`, `UIMemo.cpp:467`, `UIMemo.cpp:1579`) | No Godot shape. Use `Input.SetCustomMouseCursor` only if a feature needs it | not connected |
| `drag` | `drag.ani` | Drag in progress (`UIGuiData.cpp:230`); the legacy client also uses it for resize (`UIRender.cpp:1331`) | Shapes Drag, CanDrop, Move | connected |
| `vertical` | `vertical.ani` | Vertical drag handle (`UICozeForm.cpp:849`, `UICozeForm.cpp:857`); the legacy client loads the drag art here | Shape VSize | connected |
| `horizontal` | `vertical.ani`, turned by 90 degrees in the converter | None. The legacy client uses the drag art for resize (`UIRender.cpp:1331`) | Shape HSize. The right edge of the big map | connected |
| `forward-diagonal` | `vertical.ani`, turned by 45 degrees in the converter | None. The legacy client uses the drag art for resize (`UIRender.cpp:1331`) | Shape FDiagSize. The lower right corner of the big map | connected |
| `backward-diagonal` | `vertical.ani`, turned by -45 degrees in the converter | None. The legacy client uses the drag art for resize (`UIRender.cpp:1331`) | Shape BDiagSize | connected |
| `wait` | `wait.ani` | Wait for the server (`GameAppInterface.cpp:1074`, `UIItemCommand.cpp:1802`, `UIDoublePwdForm.cpp:395`) | Shapes Busy, Wait. `WaitPopup` sets the default shape to Busy | connected |
| `forbid` | `forbid.ani` | Scene event or item that the character cannot use (`WorldScene.cpp:955`, `WorldScene.cpp:989`) | Shape Forbidden (UI): also a Blacksmith slot that does not take the dragged bag item (Godot shows it while `_CanDropData` is false), the slots during the forge progress (`ItemCell.SetLocked`), a craft window slot that does not take the dragged bag item, the craft window slots from Start to the result (`ItemCell.SetLocked`), the own trade slots after the own lock (`ItemCell.SetLocked`), the slots of the other side of the trade until the other player locks (`ItemCell.SetBlocked`), an own trade slot that does not take the dragged bag item, a stall setup slot that does not take the dragged bag item, the stall setup slots after the stall opens (`ItemCell.SetLocked`), the bank and vault slots past the capacity (`ItemCell.SetBlocked`), the vault slots during the wait after a vault action (`ItemCell.SetLocked`), and a vault slot that does not take the dragged bag item. `WorldCursor.Forbid`, shown by `PlayerController` over a scene event that the player cannot use, on all of the world while a state restriction stops the walk (`StateRestrictions.CanWalk`), and over a monster while a state restriction stops the attack and Ctrl is not held. Held in place of `skill` while a skill is armed: on all of the screen while a state restriction stops the skill, and on all of the world while a state restriction stops the walk. The original shows no state on the pointer (user decision) | connected |
| `attack` | `attack.ani` | Mouse on a character that can be attacked (`WorldScene.cpp:973`, `WorldScene.cpp:1000`) | `WorldCursor.Attack`, shown by `PlayerController` while `CharacterPicker` finds a live monster or a live PK enemy under the mouse (`PlayerAttack.CanAttack`), and no state restriction stops the attack. Also over a live resource that the default skill can gather (`PlayerAttack.FindLifeSkill`), for example a tree with an axe in the hand. If the default skill cannot gather it, an active life skill of the same kind can, for example Fishing on a ship. Repair needs the default skill. While the default skill is a life skill, a monster shows `normal`, as in the original. While Ctrl is held with no Shift (forced attack), also on each live character other than the main character, NPC included, with no state restriction check. It changes on the Ctrl press and release with no mouse move | connected |
| `skill` | `skill.ani` | A skill is ready, also an area skill (`WorldScene.cpp:356`, `WorldScene.cpp:366`, `WorldScene.cpp:859`, `WorldScene.cpp:902`) | `WorldCursor.Skill`, held by `PlayerController` on all of the screen while a skill is armed (`PlayerAttack.ArmedSkill`) and no state restriction stops the skill. On the world, also no state restriction stops the walk. If a state restriction stops the skill, the cursor is `forbid` | connected |
| `land` | `land.ani` | Walk from a ship to land (`WorldScene.cpp:412`); the `sCursor` 9 of a portal scene event (`objevent.txt`) | `WorldCursor.Land`, shown by `PlayerController` over a portal with no character that the player can attack under the mouse, and while the character follows the held mouse button (auto walk). The original shows no special cursor in auto walk (user decision) | connected (portal, auto walk), not connected (ship to land) |
| `board` | `sail.ani` | Only through the `sCursor` field of a scene event (`WorldScene.cpp:67`) | `WorldCursor.Board`, shown by `PlayerController` over a scene event whose `cursor` is `board`: the dock, from a ship. On foot the dock shows `forbid` | connected |
| `pick` | `pick.ani` | Mouse on an item that can be picked up (`WorldScene.cpp:960`) | `WorldCursor.Pick`, shown by `PlayerController` while `GroundItemSpawner.Pick` finds a ground item that can be picked up under the mouse: its model box, or its name label while the label shows. Ground items come after scene events and before characters, as in the original. An item that cannot be picked up shows `normal` | connected |
| `camera` | `camera.ani` | Camera turn, right mouse button held (`WorldScene.cpp:712`) | `WorldCursor.Camera`, held by `FollowCamera` while `camera_turn` is held after a press on the world. A press on a UI control, for example a right-click on a bag item, does not show it | connected |
| `chat` | `chat.ani` | Mouse on an NPC that can talk (`WorldScene.cpp:994`) | `WorldCursor.Chat`, shown by `PlayerController` while `CharacterPicker` finds an NPC under the mouse | connected |
| `player` | `mouseright.ani` | Mouse on another player character (`WorldScene.cpp:1009`) | `WorldCursor.Player`, shown by `PlayerController` while `CharacterPicker` finds a live player, other than the main character, that is not a PK enemy (`CastCheck.IsPlayerKillingEnemy`) under the mouse | connected |
| `hide` | `hide.ani` | Only through the `sCursor` field of a scene event (`WorldScene.cpp:67`) | `WorldCursor.Hide`, shown by `PlayerController` over a scene event whose `cursor` is `hide` | connected |
| `search` | `search.ani` | Only through the `sCursor` field of a scene event (`WorldScene.cpp:67`) | `WorldCursor.Search`, shown by `PlayerController` over a scene event whose `cursor` is `search`, and over a monster while Alt is held, also in front of a scene event or a ground item (Alt + click opens the monster info window) | connected |
| `block` | `block.ani` | Mouse on a blocked terrain cell (`WorldScene.cpp:1061`) | `WorldCursor.Block` | not connected |
| `repair` | `repair.ani` | NPC repair state (`STNpcTalk.cpp:143`, `STNpcTalk.cpp:189`) | `WorldCursor.Repair`, held by `HudScreen` from `StartRepair` to `EndRepair`, while the repair state is active (`RepairState`). A hold wins over the UI, so the bag window also shows it. While a skill is armed, the skill cursor holds in its place. When the skill hold ends, `HudScreen._Process` holds `repair` again | connected |
| `feed` | `feed.ani` | NPC feed state (`STNpcTalk.cpp:165`) | `WorldCursor.Feed`, held while the feed state is active. The legacy client cannot start the feed state: the code that makes `CFeedState` is a comment (`UIItemCommand.cpp:1970-1980`), and no server packet starts it | not connected |

The legacy states `stSize`, `stLevel` and `stHover` have no key. They share the art of `drag` and `active`.
