# Respawn packets

The death window and the revive offer. The client opens the death window when the player dies in a hit (see
[actions.md](actions.md#skill_tar-4)), and the respawn comes as a map entry (see [view.md](view.md#entermap-516)).

## QueryRelive (535)

`CMD_MC_BASE + 35`. Server to client. Reader: `QueryRelive` (`src/OpenPKO.Legacy.Protocol/Messages/Play/QueryRelive.cs`).

**Payload:** `u32 worldId, string text, u8 reliveType`. Server: `CCharacter::SetRelive` (`Character.cpp:656-680`).
The text is empty when the caller gives none. The original client reads it as `szSrcChaName`
(`PacketCmd_SC.cpp:2549-2557`) and shows it as the question of a yes/no box (`UIStartForm.cpp:726-731`).

**To:** self. worldId is the character `SetRelive` runs on.

**When sent:**

| Situation | Function | reliveType | text |
|---|---|---|---|
| A revive skill of another player hits a dead player | Lua `SetRelive` (`Expand.h:3126-3172`) from `Skill_Fh_End` (`skilleffect.lua:1452-1455`) | 2 ORIGIN | `"role <name>\n\n wish to revive you. Accept?"` |
| GM `&lua_all RevivePlayer("<name>")` | Lua `SetRelive` from `RevivePlayer` (`server/GameServer/Addons/utils.lua:50-58`) | 2 ORIGIN | `"Player<name>\n\n wish to revive you. Accept?"` |
| The player dies on a map whose script `check_repatriate_<map>` returns 0 | `CCharacter::Die` (`Character.cpp:1721-1736`), text from `get_repatriate_hint_<map>` | 4 MAP | the script text |

- Lua `SetRelive` refuses a target that already has an open offer (system notice `GM_EXPAND_H_00007`) and a ship.
- `SetRelive` with type ORIGIN and level 0 returns before it writes the packet. The die return NORIGIN calls it so
  (`CharacterPrl.cpp:321-322`): a refusal sends nothing back.
- The shipped scripts have no `check_repatriate_<map>` function (`calculate/functions.lua` has only
  `get_repatriate_city_guildwar` and `get_repatriate_city_guildwar2`), so the MAP offer is not sent with them.

**Our handling**

- `QueryReliveDecoder` (`src/OpenPKO.Client.LegacyBridge/Play/QueryReliveDecoder.cs`) makes
  `ReviveOfferedEvent(worldId, text, (RespawnChoice)reliveType)`.
- The subscriber is `WorldScene.ShowReviveOffer`. It logs the offer and calls `DeathPrompt.ReceiveOffer`.
  `HudScreen.ShowDeathPrompt` opens `ReviveOfferPopup`, a `ConfirmPopup` with the server text as it comes and the
  buttons Accept and Decline.
- `DeathPrompt.AnswerOffer` treats each type that is not ORIGIN as MAP, as the original client does
  (`UIStartForm.cpp:733-761`).

**Live check, 2026-10-19:** GM `&lua_all RevivePlayer("GM6")` on the dead GM6 sent type 2 with the text
`"PlayerGM6\n\n wish to revive you. Accept?"`.

## DieReturn (10)

`CMD_CM_BASE + 10`. Client to server. Writer: `DieReturnRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Play/DieReturnRequest.cs`), encoder `DieReturnEncoder`
(`src/OpenPKO.Client.LegacyBridge/Play/DieReturnEncoder.cs`) for `ChooseRespawnCommand`.

**Payload:** `u8 reliveType`. Original client: `CS_DieReturn` (`PacketCmd_CS.cpp:282-292`).

**Values** (`EPlayerReliveType`, `CompCommand.h:286-291`, `RespawnChoice` in `OpenPKO.Client.Messages`):

| Value | Name | `RespawnChoice` | Sent by |
|---|---|---|---|
| 0 | NONE | `None` | never |
| 1 | CITY | `Town` | the town button of the death window |
| 2 | ORIGIN | `InPlace` | Accept on an ORIGIN offer |
| 3 | NORIGIN | `InPlaceDeclined` | Decline or Esc on an ORIGIN offer |
| 4 | MAP | `MapTown` | Accept on a MAP offer |
| 5 | NOMAP | `MapTownDeclined` | Decline or Esc on a MAP offer |

**Server:** `CharacterPrl.cpp:317-324` stores the type in `m_chSelRelive` and resets the open offer. NORIGIN calls
`SetRelive(ORIGIN, 0)`, which sends nothing. The server uses the choice only when the wither time ends, in
`CCharacter::OnDie` (`Character.cpp:1473-1547`), and only while the exist state is WITHERING or later:

- CITY: `BackToCity(true)`, then the Lua `Relive`. The player comes back as NATALITY at the birth point, also on the
  same map. The client gets an EnterMap 516.
- ORIGIN, if the offer level is more than 0: the Lua `Relive_now`, then `SwitchMap` to the same map and position with
  `enumSWITCHMAP_DIE`. The client gets an EnterMap 516.
- MAP: `BackToCity(true, get_repatriate_city_<map>)` if the map does not repatriate the dead.
- NOMAP and NONE: nothing. The player stays dead.

**Our handling**

- `DeathPrompt` (`src/OpenPKO.Client/Features/Respawn/DeathPrompt.cs`) makes the command. `WorldScene.ReturnToTown` and
  `WorldScene.AnswerReviveOffer` send it.
- The town button sends CITY once, then shows as disabled until the respawn. It closes an open offer, as
  `UIStartForm.cpp:762-774` does. The original client hides the death window at once; the approved design keeps it open
  with the disabled button.
- Accept closes the death window. Decline closes only the popup.
- The respawn: `WorldScene.SwitchMap` calls `ResetWorldState`, which calls `DeathPrompt.Respawn` and closes the death
  window and the popup.

**Live check, 2026-10-19:** GM6 was killed by a Sentry Crab on `garner` at (1775, 2517). Accept on the offer sent 2;
the server sent EnterMap 516 with enter type Edge at the same place. After the next death, the town button sent 1; the
server sent EnterMap 516 with enter type Edge at (2232, 2787) in Argent.

## The death window

`DeathPrompt.Die` opens the window when `WorldScene` emits `PlayerDied`. The original client opens `frmRelive` at the
start of the ready-to-die state (`STReadyDie.cpp:37`, `CStartMgr::MainChaDied`, `UIStartForm.cpp:1030-1083`):

- The text is `StringSet` 762 on land (key `death-window.land`), with the title "Revive".
- On a ship the title is "Ship sunk" (`death-window.ship-title`). The text is `StringSet` 761 in two parts: what
  happens now (`death-window.ship`) and the next step in a warning notice (`death-window.ship-notice`).
- On land, the window does not open on the maps `teampk`, `starena1`, `starena2` and `starena3` (compared with no
  case). On a ship it always opens.
- At death the client also closes the NPC dialog, cancels walk requests and releases `PlayerController`, so a click
  does not move the player or talk to an NPC.

## Gaps

- The original client closes the trade windows and the ship window at death. The port has neither window yet.
- The GM kill `&lua_all Hp_Endure_Dmg(GetPlayerByName("<name>"), 10000000)` only sets HP: the server does not call
  `SetDie`, so the player does not wither and no hit comes. If an AttributeSync with HP 0 follows, the client opens
  the death window, as the original does (`HMAttack.cpp:500-503`), but a die return has no effect. The player respawns
  at the next log in. This has no live check with the sync rule. See finding 24 in
  [README.md](README.md#most-important-findings).
- The MAP offer and the answers MAP and NOMAP have no live check. The server needs a map script
  `check_repatriate_<map>` (with `get_repatriate_hint_<map>` and `get_repatriate_city_<map>`) to send the offer, and
  the shipped scripts have none.
- A ship that sinks with no hit has no live check of the death window. A ship with no fuel (`Resume`,
  `calculate/AttrCalculate.lua:1785-1820`) loses 2.5 % of its maximum HP each 5 s. At HP below 0 the server sends a
  ScreenNotice 860 `"Boat <name> destroyed and sunk, ..."` and an AttributeSync 509 (type AUTO_RESUME) for the ship
  with HP below 0, and nothing more: no hit, no CHANGE_CHA, no QueryRelive and no EnterMap (`CharacterRun.cpp:308-318`,
  `SetDie`, then `BoatDie`). The server waits for a die return. The original client runs `ChaDied` for an AttributeSync
  that is not INIT with HP ≤ 0 (`HMAttack.cpp:500-503`), so it opens `frmRelive`. `WorldScene.ChangeAttributes` does
  the same. See finding 25 in [README.md](README.md#most-important-findings).
- A death in a hit on a ship: the client opens the window with the ship text when the hit kills the main character,
  and the town respawn after it is a map entry that names the player's character.
- The client does not open the death window for a character that enters the world already dead.
- The respawn is cleared only on the map entry (`WorldScene.SwitchMap`). The server sends the own character no
  BeginSee 504 with exist state NATALITY for CITY and ORIGIN: both come as EnterMap 516 (live check). A server that
  revives the player with only a BeginSee would leave the death window open.
