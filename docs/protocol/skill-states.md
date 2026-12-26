# Skill states

The skill states of each character in sight: packet 511, the state list of AddItemCha 532, and how the client
applies the state blocks of EnterMap, BeginSee, SKILL_SRC and SKILL_TAR, and the area states 522 and 523. The research is
[How the original syncs and shows skill states](https://github.com/milten21/TalesOfPirates_Private/issues/276#issuecomment-6577245321),
sections 1 and 2.

## The full state list

`SkillState.ReadList` (`Messages/Characters/SkillState.cs`), after a `u32 serverTime` that the caller reads. Server:
`WriteSkillState` (`FightAble.cpp:1170-1191`).

| Field | Type | Notes |
|---|---|---|
| serverTime | u32 | Server `GetTickCount()`, ms |
| count | u8 | |
| id | u8 | State id, a row of `skill-states.json` |
| level | u8 | |
| duration | i32 | Seconds. 0 = no time limit (the server writes 0 when `lOnTick < 1`) |
| startTime | u32 | Server tick at the start, ms. 0 when duration is 0 |

The last four fields repeat `count` times.

**Time left.** `SkillStateMapper.ToSkillStates` (`src/OpenPKO.Client.LegacyBridge/Play/SkillStateMapper.cs`) gives
`CharacterSkillState(Id, Level, TimeLeft, Duration)`. `TimeLeft` = `startTime / 1000 + duration - serverTime / 1000`
whole seconds, as `ReadChaSkillStatePacket` (`PacketCmd_SC.cpp:3427-3451`). A result of 0 or below is 0 (the original
gets a huge unsigned value). `Duration` is the `duration` field in seconds. `TimeLeft` and `Duration` are `null` when
duration is 0. The client counts the time left down from the time it gets the list.

The full list comes in 511, in EnterMap (the player character, `CharacterCmd.cpp:218`), in BeginSee
(`Character.cpp:582`), in AddItemCha 532 (`CharacterPacket.cpp:545`) and in the ships of EnterMap
(`CharacterPacket.cpp:520-545`). The bridge maps all of them with `SkillStateMapper.ToSkillStates`.
`MapEnteredEvent.SkillStates` carries the list of the player character, `MapEnteredEvent.ShipSkillStates` the list of
each own ship by ship world id, and `CharacterAppearedEvent.SkillStates` the list of the character in BeginSee. Each
ship block has its own `serverTime`. The original applies each ship list (`PacketCmd_SC.cpp:266-284`).
`WorldScene.PlacePlayer` queues each list. Only the ship that is the main character is in sight, so the lists of the
ships in the dock are dropped.

## SkillStateSync 511

**Type:** S→C game, `CMD_MC_SYNASKILLSTATE` (`CMD_MC_BASE + 11`, `NetCommand.h:303`), `Opcode.SkillStateSync`.
Reader: `SkillStateNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/SkillStateNotice.cs`). Decoder:
`SkillStateSyncDecoder` (`src/OpenPKO.Client.LegacyBridge/Play/SkillStateSyncDecoder.cs`). Original client:
`SC_SynSkillState` (`PacketCmd_SC.cpp:1257-1271`).

**Payload:** `u32 worldId`, then [the full state list](#the-full-state-list).

**Server.** The writers are `SynSkillStateToSelf` (`FightAble.cpp:1076`), `SynSkillStateToEyeshot` (`:1101`) and
`SynSkillStateToUnit` (`:1128`). Only `SynSkillStateToEyeshot` has callers, so the packet always goes to the eyeshot,
the owner included (`NotiChgToEyeshot(pk, true)`).

| Site | Situation |
|---|---|
| `FightAble.cpp:2505` (`OnSkillState`) | The 1 s state timer (`CharacterRun.cpp:152`, `Character.cpp:135`), for a live character with at least one state. A state that ends by time is removed with no packet (`:2439`), and this list reports it |
| `FightAble.cpp:2485` (`OnSkillState`) | The same tick, to the source character of each state, when it is not the system character and not the character itself |
| `Character.cpp:4596`, `:4602` (`AddSkillState`) | A state is added or its level changes, with notice. Also to the source character. Lua `AddState` passes no notice (`Expand.h:812`), so a skill state comes first in SKILL_TAR or at the next 1 s tick |
| `Character.cpp:4706` (`DelSkillState`) | A state is removed with notice: STOP_STATE (`CharacterPrl.cpp:2184`), hide and show (`:4939`, `:4952`), the GM hide (`CharacterSuperCmd.cpp:114`, `:120`), the stall state (`:3265`, `:3267`), the party fruit states 217 and 218 (`GameAppNet.cpp:1081-1171`), Lua `RemoveState` (`Expand.h:871`) |
| `FightAble.cpp:460` (`SkillTarEffect`) | After a hit, to the player main character of the caster, when the caster is not that main character (a ship) |
| `FightAble.cpp:2529` (`RemoveOtherSkillState`) | Boarding or leaving a ship (`SkillInBoat`, `SkillOutBoat`), with at least one state |
| `Character.cpp:805` (`SetEquipValid`) | An equipment item becomes valid or not valid, with sync |
| `CharacterCmd.cpp:901`, `:1039`, `:1227`, `:2252`, `:2897` | Equip, consumable use, unequip, item removal that changes the equipment, item repair |
| `CharScript.cpp:5639`, `Expand.h:28`, `:69` | Lua `RefreshCha`, `SynLook`, `EquipItem` |
| `StateCell.cpp:43`, `:87`, `MgrUnit.cpp:105`, `:202` | A character goes into or out of a map cell or a manager unit with area states |

At death `SetDie` removes all states with no packet (`FightAble.cpp:529-530`). A 511 with no states follows only when
the death came from `AddSkillState`, `DelSkillState` or the state timer.

**Client.** `SkillStateSyncDecoder` gives `SkillStatesChangedEvent(WorldId, States)`. `WorldScene` queues it as a full
list of that character (see [The state list in the client](#the-state-list-in-the-client)).

**Confirmed live on 2026-11-06** (`GM1` in `OpenPKO.Client.Cli`, Stealth 123 level 1 taught with `&skill 123,1,0`): the
SKILL_TAR of the cast on the caster carried state 43 level 1 in its target block, with duration 21 s. A 511 with the
same state came each 1004 ms, with 20 s left at the first one. `&lua_all RemoveState(GetPlayerByName("GM1"), 43)`
gave a 511 with no states. The 511 bytes are pinned in `SkillStateNoticeTests` and `ServerConnectionTests`, and the
SKILL_TAR bytes in `ServerConnectionTests`.

**Gaps:** none.

## AddItemCha 532

**Type:** S→C game, `CMD_MC_ADD_ITEM_CHA` (`CMD_MC_BASE + 32`, `NetCommand.h:322`), `Opcode.AddItemCharacter`.
Reader: `AddItemCharacterNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Boats/AddItemCharacterNotice.cs`). Decoder:
`ShipStateListDecoder` (`src/OpenPKO.Client.LegacyBridge/Ships/ShipStateListDecoder.cs`). Original client:
`SC_AddItemCha` (`PacketCmd_SC.cpp:709-734`).

**Payload:** `u32 mainCharacterId`, then a [Ship](view.md#ship).

**Server.** `SynAddItemCha` (`Character.cpp:5439-5446`), to self, from `CPlayer::AddBoat` (`Player.cpp:279`), when the
player has a main character. Callers: a ship built at the shipyard (`CharBoat.cpp:1028`), each own ship at login
(`CreateGamePlayer`, `LoadBoat`, `CharBoat.cpp:1135-1156`, `:1383`), and a ship that the player gets as an item:
pick up (`CharacterCmd.cpp:1384`), stall purchase (`CharStall.cpp:873`), trade (`CharTrade.cpp:1715-1974`).

**Client.** `ShipStateListDecoder` gives `SkillStatesChangedEvent` with the ship world id and the ship state list. A
ship in the dock is not in sight, so `WorldScene` drops it.

**Gaps:** the ship itself (actor, attributes, cargo) is read and dropped. The own ship list does not get the new ship
(see [ships.md](ships.md#berthlist-841)).

## The state blocks of SKILL_SRC and SKILL_TAR

- SKILL_SRC (see [actions.md](actions.md#skill_src-3)): `u8 count`, then `{u8 id, u8 level}` × count. The eyeshot writer
  writes the changed count and then all states (`FightAble.cpp:648-665`). `SkillStateLevel.ReadList` reads a missing
  byte as 0, as `RPacket::ReadChar` does (`Packet.cpp:451-460`), and skips id 0, so a count larger than the bytes left
  does not throw. `CharacterCastEvent.SkillStates` carries the pairs with no time.
- SKILL_TAR (see [actions.md](actions.md#skill_tar-4)): the target block is a full list. The bridge keeps id and level
  in `CharacterHitEvent.Target.SkillStates` and drops the times, as the original (`PacketCmd_SC.cpp:972-985`).
  `Target.SkillStates` is `null` when the packet has no target block. The source block is read and not passed on:
  `Source.SkillStates` is always `null`, as the original never reads it (`:1011-1012`).

## The state list in the client

`SkillStateList` (`src/OpenPKO.Client/Features/SkillStates/SkillStateList.cs`) is the state list of one character,
`Character.SkillStates`.

| Source | Type | Empty list | Time | When |
|---|---|---|---|---|
| 511, AddItemCha, EnterMap (the player and its ships), BeginSee | `Full`: replaces the list | Clears the list | From the list | Next frame |
| SKILL_TAR target block | `Hit`: replaces the list | Changes nothing | Time left and duration kept from the last full list for a known id, none for a new id | At the hit trigger, after the HP and before the death |
| SKILL_SRC block | `Cast`: adds and changes, removes nothing | Changes nothing | As `Hit` | Next frame |

- An id with no row in `skill-states.json`, or level 0, is dropped, as `CChaStateMgr::Synchro` (`ChaState.cpp:76-84`).
- `WorldScene.QueueStateList` drops a list for a character that is not in sight. `StateListQueue` keeps the hits on
  that character that wait in `HitQueue`, and `ApplyQueuedStateLists` applies the list in `_Process` after `ShowHits`,
  when those hits are shown, as `CSynchroManage::FrameMove` does (`HMSynchroObj.cpp:54-100`).
- `WorldScene.ApplyHitResult` applies the SKILL_TAR target block at the hit trigger, as `CAttackEffect::_Exec`
  (`HMAttack.cpp:61-112`).
- The list empties when its character leaves sight (`CharacterRegistry.Remove`, `Detach`), at its death
  (`Character.Die`), at a map change (`CharacterRegistry.RemoveAll`), at logout and at a character change
  (`WorldScene.LogOut`, `EndPlay`). The queued lists are dropped too.
- `SkillStateList.Changed` gives `SkillStateChange(Added, Removed, Kept)` when a state comes, goes or changes level.
  A new time of a kept state gives no event.
- `SkillStateLook`, `SkillStateMotion`, `StateRestrictions` and the state icon rows read `SkillStateList`. The fill of
  a state icon is 1 - time left / duration. A state with no time limit has no fill.
- The game log writes the state list of the main character at each change: `skill states of <name>: [...]`.
- `OpenPKO.Client.Cli`: `wait-state <state id> <on|off>` waits for a 511 or a hit block of the own character with or
  without the state. `stop-state <state id>` sends [STOP_STATE](actions.md#stop_state-20) (see
  `docs/agents/client-cli.md`).

**Gaps:**

- The SKILL_TAR source block is read and dropped, as the original.

## Toggle skills and charge in the client

- A skill is a toggle skill when `cast.toggleStateId` is not 0 (106 Energy Shield → 83, 123 Stealth → 43, 244
  Replicate → 43). `SkillStateList.HasToggleState` is true while the state list of the main character has that state.
  The look changes at each state list change, so the frame comes at the hit trigger of the cast (SKILL_TAR block) and
  goes at the next list without the state.
- `HudScreen` passes the main character list to `HotbarView`, `SkillWindow` and `InventoryWindow` at each change.
  `HotbarSlotCell`, `SkillIconCell` and `ItemCell` show the toggle frame (the `ToggleFrame` component in
  `src/OpenPKO.Client/UI`, theme keys `toggle-frame.corner` and `toggle-frame.corner.shadow`: four gold corners that move 1 pixel out and back each 0.1 s, as `CSkillCommand::_imgActive`). The skill tooltip adds "Active. Use again to turn off." while the skill is on.
- A use while the skill is on sends [STOP_STATE](actions.md#stop_state-20). Skill 244 has no special code: while 43 is
  on, its slots show the frame and a use sends STOP_STATE 43.
- Charge (`chargedEquipSlot`: 9 Thunderstorm → slot 7, 10 Fog → slot 8, 11 Tornado → slot 5):
  `SkillStateList.FindChargedSlots` gives each slot whose item has item type 29, as `CEquipMgr::FrameMove`
  (`UIEquipForm.cpp:1671-1690`). The equipment cell of that slot shows the frame, and each hotbar slot of an item with
  the same item id (`Hotbar.IsToggled`). The original shows the 6-frame `charge.tga` animation on the equipment cell
  only, as a hotbar slot cannot hold an equipped item.

## State restrictions in the client

`StateRestrictions` (`src/OpenPKO.Client/Features/SkillStates/StateRestrictions.cs`) reads the `restrictions` of the
states in the list of the main character: `move`, `attack`, `skill` and `useItem`. An action is stopped when any
state in the list has its restriction. The client does not read the other restrictions; the server checks them.
Research: [Skill state rules in input](https://github.com/milten21/TalesOfPirates_Private/issues/277#issuecomment-6613704463).

| Action | Fails when | Message | Where |
|---|---|---|---|
| A click that attacks with the default skill | attack is stopped | 151 | `CastCheck.CheckAttackRestriction` |
| A skill fire click, the skill repeat | skill is stopped (the attack for the default skill) | 152 (151) | `CastCheck.CheckFireClick` |
| A skill arm press, an item use with a skill | skill is stopped | 748 | `CastCheck.CheckArmPress` |
| An item use | item use is stopped | 678 | `WorldScene.UseBagItem`, before the skill item check (`UIItemCommand.cpp:1951`) |
| A walk that does not start from a world click | walk is stopped | 406 | `WorldScene.StartNavigator` |

- In `CastCheck` the state checks come after the bank check and before the active check
  (`UISkillCommand.cpp:159-211`, `IsSkillUse.cpp:60-75`).
- While the walk is stopped, `PlayerController` drops each left click in the world with no message, except Alt + click
  on a monster. The click ends the follow of another player, except Alt + click on a player that can be followed. A
  walk that `WorldScene.StartNavigator` refuses ends the follow too. The pointer is `forbid` on all of the world
  (see `docs/agents/cursors.md`).
- When the walk becomes stopped, `WorldScene.FollowMainCharacterStates` ends the walk requests, but not the
  follow of another player, which waits until the walk is free, and
  `PlayerController.Halt` stops the walk where the character is and ends the attack. The client sends nothing. The
  server cancels the move (MOVE CANCEL) and the fight. When the walk is free again and the player still holds the left
  button of a held-button walk, `PlayerController.ResumeHeldWalk` starts it again toward the pointer.
- A state that stops only the attack or the skill changes nothing at once: the server ends the fight with SKILL_SRC
  CANCEL 0x80 and `PlayerAttack` ends the attack.
- A FailedAction ACTFORBID for a refused MOVE or SKILL shows no text, as the original.

## Area states: AStateBeginSee 522 and AStateEndSee 523

Research: [How the original shows area states](https://github.com/milten21/TalesOfPirates_Private/issues/300#issuecomment-6614847788).
Decision: [Area states in the port](https://github.com/milten21/TalesOfPirates_Private/issues/304#issuecomment-6779388044).

**Type:** S→C game, `CMD_MC_ASTATEBEGINSEE` (`CMD_MC_BASE + 22`, `NetCommand.h:311`), `Opcode.AreaStateBeginSee`, and
`CMD_MC_ASTATEENDSEE` (`CMD_MC_BASE + 23`, `NetCommand.h:312`), `Opcode.AreaStateEndSee`. Readers: `AreaStateBeginSee`
and `AreaStateEndSee` (`src/OpenPKO.Legacy.Protocol/Messages/Play/`). Decoder: `AreaStateDecoder`
(`src/OpenPKO.Client.LegacyBridge/Play/AreaStateDecoder.cs`). Original client: `SC_AStateBeginSee` and `SC_AStateEndSee`
(`PacketCmd_SC.cpp:658-706`), `NetAreaStateBeginSee` and `NetAreaStateEndSee` (`NetProtocol.cpp:2606-2680`).

**Payload of 522:**

| Field | Type | Notes |
|---|---|---|
| cellX | i16 | Column of the 2 m cell |
| cellY | i16 | Row of the 2 m cell |
| count | u8 | Count of the entries, placeholders included |
| stateId | u8 | State id, a row of `skill-states.json`. 0 = a placeholder: the entry ends here |
| level | u8 | Only when stateId is not 0 |
| sourceWorldId | u32 | Only when stateId is not 0. The caster, or 0 for the weather |
| fightId | u8 | Only when stateId is not 0 |

The last four fields repeat `count` times. The writer is `CSkillState::WriteState` (`SkillState.h:367-390`). It writes
a placeholder for a state with `IsShowCenter` 1 (`skill-states.json` `areaState.isCenterCellOnly`) on each cell that is
not the centre cell of the skill area, so a centre-only state comes on one cell only.

The server writes `count` from an `unsigned char` (`SkillState.h:369`) and `sourceWorldId` from an `unsigned long`
(`SkillState.h:31`, `:385`). The original client reads them into a `char` and a `long` (`PacketCmd_SC.cpp:665`, `:672`,
`NetProtocol.h:79`, `:613`). Our reader follows the server: u8 and u32.

**Payload of 523:** `i16 cellX`, `i16 cellY`.

The server cell is 200 × 200 cm (`MapRes.cpp:28`), so the cell corner is `cell × 2` m.

**Server.**

| Site | Packet | Situation |
|---|---|---|
| `SubMap::NotiStateCellToEyeshot` (`SubMap.cpp:1210-1253`), from `RangeAddState` (`SubMap.cpp:1154`, `:1203`) | 522 | A skill with a range state (`FightAble.cpp:1416-1421`) or the weather (`Weather.cpp:10-32`) adds a state that the cell did not have. To each player focus character in the eyeshot of the cell |
| `NotiStateCellToEyeshot`, from `CStateCell::StateRun` (`StateCell.cpp:333-336`) | 522 | The count of states on the cell changes, for example a state ends by time. The full new list; count 0 when the last state goes |
| `CStateCell::StateBeginSeen` (`StateCell.cpp:353-370`), from `CEyeshotCell::EnterEyeshot` (`EyeshotCell.cpp:50-54`) | 522 | A player focus character comes into an eyeshot cell (`SubMap.cpp:766`, `:1462`). Only for a cell with at least one state |
| `CStateCell::StateEndSeen` (`StateCell.cpp:374-391`), from `CEyeshotCell::OutEyeshot` (`EyeshotCell.cpp:91-95`) | 523 | A player focus character goes out of an eyeshot cell (`SubMap.cpp:868`, `:1456`). Only for a cell with at least one state |

`CMgrUnit::StateBeginSeen` and `StateEndSeen` (`MgrUnitEx.h:300-339`) also write the two packets. They are left out:
their callers `CMgrUnit::EnterEyeshot` and `OutEyeshot` have no caller.

The weather states are 9 Thunderstorm, 10 Fog and 11 Tornado, in `garner`, `DreamIsland`, `darkblue` and `magicsea`
(`server/GameServer/resource/<map>/<map>monster_conf.lua`).

**Client.**

- `AreaStateDecoder` gives `AreaStatesChangedEvent(CellCorner, StateIds)` for both packets. `CellCorner` is the
  cell index × 2, in meters. Placeholders are skipped. 523 gives an empty list.
- `WorldScene.ChangeAreaStates` writes the game log line `area states of the cell at <corner>: [...]` for each
  event, and passes the event to `AreaStateLook` (`src/OpenPKO.Client/Features/SkillStates/AreaStateLook.cs`).
- `AreaStateLook` stops all effects of the cell, then starts one looped effect for each different
  `areaState.effectId` of the states in the list, at the cell centre (corner + 1 m on each axis), at
  `MapGrid.GroundHeightAt` of that point. States 12 and 144 both have effect 280 and show one effect. A state with no
  `areaState.effectId` (3, 7, 95, 177) or with no row in `skill-states.json` shows nothing. The effect starts at once and
  does not wait in `HitQueue`.
- All cell effects stop at a map change (`WorldScene.ResetWorldState`), at logout and at a character change
  (`WorldScene.ClearSkillStates`). The client does not wait for 523.
- The server sends the 522 of the new map after EnterMap: `Cmd_EnterMap` sends EnterMap (`CharacterCmd.cpp:285`),
  then `SubMap::Enter` (`CharacterCmd.cpp:291`, `SubMap.cpp:766`) sends them. The client pauses the event drain when
  EnterMap comes (`CharacterSelectScreen.CompleteBeginPlay`, `WorldScene.SwitchMap`) and resumes it after the player
  stands in the new map, so these 522 are not lost.
- No client rule reads an area state: no pointer change, no walk stop, no icon, no tooltip. The server puts the state
  on each character in the cell (`StateCell.cpp:173-196`), and the state list of that character shows it.
- The original puts the effect 0.5 m from the cell corner (`NetProtocol.cpp:2618-2619`), adds effects with no
  removal of the old ones, and removes effects only on count 0. The client does not copy this.

**Confirmed live on 2026-11-11** (`GM3` in `OpenPKO.Client.Cli`, Healing Spring 122 level 1 cast at (2165, 2778) in
`garner`): 30 cells (5 columns, 6 rows, corners (2160, 2772) to (2168, 2782)) came in 522. 29 cells gave no state
id, because the state is centre-only, and the cell with corner (2164, 2778) gave state 2. When the state ended, the centre cell came again in 522 with no state.

**Gaps:**

- The level, the source world id and the fight id of each entry are read and dropped. The original client does not use
  them for the effect either.
- `areaState.isCenterCellOnly` is not read: the server sends the placeholders.
