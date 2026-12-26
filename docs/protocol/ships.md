# Ship packets

The ship build, the harbor lists and the ship launch. The change of the main character is the NotiAction
[CHANGE_CHA (17)](actions.md#change_cha-17). The ship and the player's character appear and go with a switch BeginSee and EndSee (see
[view.md](view.md#characterbeginsee-504)). To dock, the client sends the [EntityEvent (345)](actions.md#entityevent-345)
of the dock character.

The legacy protocol calls a dock a berth (`CMD_MC_BERTH_LIST`, `BerthList`, `BerthListDecoder`). The client and the
client messages call it a dock (`DockListShownEvent`, `DockShip`).

The legacy protocol calls the bow a header and the component an equipment (`byHeader`, `byEquipment`). The client
messages call them bow and component (`ShipBuildPart`, `BuildShipCommand`).

## Ship combat

No packet is only for the ship. The ship attacks and casts with the packets of the land:

- The server sends CHANGE_CHA at boarding first (`FightAble.cpp:1645`), then the skill bag
  ([SkillBagSync (510)](skills.md#skillbagsync-510), MODI) at `FightAble.cpp:1658-1660`.
- The skill bag has the world id of the player's character, never of the ship. Its first entry at boarding is the
  Cannon Shot (27), the default skill of the ship.
- The caster id is the ship: [BeginAction (6)](actions.md#beginaction-6) [SKILL](actions.md#skill-2) carries the ship
  world id (`ProCirculateCS.cpp:23-33`), [SKILL_SRC](actions.md#skill_src-3) has the ship id in the header
  (`FightAble.cpp:584-592`), and [SKILL_TAR](actions.md#skill_tar-4) has the ship id as the source in the body
  (`FightAble.cpp:818-830`).
- The SP of the player's character pays the skill cost (`FightAble.cpp:1283-1302`). The SP of the ship is its fuel.
- The Cannon Shot is an area skill (apply type 2). For an area skill the server reads the two target fields as a map
  point, not as a world id and a handle (`CharacterCmd.cpp:537-570`, `FightAble.h:161-165`). The original client sends
  the position of the clicked monster (`STAttack.cpp:570-590`, `625-634`). The server range to a point has no target
  radius (`FightAble.h:155-160`).
- The Cannon Shot fires once for each request. The server ends the fight with Stop (`FightAble.cpp:1430-1431`, the only
  place that sets Stop). A request in the cooldown waits on the server and fires when the cooldown ends
  (`FightAble.cpp:137-152`, `333-342`).

**Our client:** `PlayerAttack` uses the attack code of the land on a ship. A left click on a live monster fires the
default skill. For an area skill it sends the position of the monster as the ground point, with the range of the
caster radius and the skill distance. A Stop counts as a fight, so the attack sends again after each shot. A click on a
wreck or on an other ship walks to it. `CastCheck` reads the SP of the player's character. A ship swings when it stops,
with no turn wait, at the normal pose speed.

## BoatCreateInfo (838)

`CMD_MC_ROLEBASE + 38` (`NetCommand.h:463`). Server to client. Reader: `BoatInfo`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatInfo.cs`), the reader of [BoatInfo (845)](#boatinfo-845).

**Payload:** the payload of [BoatInfo (845)](#boatinfo-845). For a ship under construction the ship id is 0 and the ship
name is empty. The berth is the name of the dock where the new ship will stay. The part flags are the index of each
part in the option list of the ship row (`shipinfo.txt` columns Mobility, Fore, Artillery and Component). The money is
the sum of the prices of the ship parts, which is the build cost. `CCharBoat::SyncAttr` (`CharBoat.cpp:175-388`) writes
it, `SC_CreateBoat` (`PacketCmd_SC.cpp:2039-2091`) reads it.

**To:** self.

**When sent:**

| Situation | Function | Part flags |
|---|---|---|
| A ship builder NPC option with the Lua action `CreateBoat(ship, dock)` (`MisSdk/MissionSdk.lua:3981-3988`, for example `MisScript/NpcScript03.lua:315-340`) | `lua_CreateBoat` (`CharScript.cpp:3530-3554`), `CCharBoat::Create` (`CharBoat.cpp:402-513`) | 0 for all parts; the first option of each list |

`Create` sends no packet and a system notice instead when the player has a launched ship (`GM_CHARBOAT_CPP_00004`),
trades (`_00005`), has a stall (`_00006`), has a locked bag (`_00007`, `_00008`), reads a book (`_00009`), has no free
ship place (`_00011`) or has a full bag (`_00012`, a bicker notice). A construction that is in progress is freed with no
notice before the new one starts. When a table row is missing, `SyncAttr` sends a notice and `Create` frees the
construction (`_00010`, `_00014`). The NPC checks the level and the class of the ship before it offers the option
(`BoatBuildCheck`, `CCharBoat::BoatLimit`, `CharBoat.cpp:88-139`).

**Our handling**

- `ShipBuildDecoder.DecodeStarted` (`src/OpenPKO.Client.LegacyBridge/Ships/ShipBuildDecoder.cs`) makes
  `ShipBuildStartedEvent(ShipBuild)` with the ship type name, the hull name, the bow, the engine, the cannon and the
  component (index and name) and the stats: cost, attack, durability, speed, range, defense, fuel, fuel usage, firing
  speed and capacity. A ship that is not upgradable has no bow and no engine.
- `WorldScene.OpenShipBuild` finds the ship row by the ship type name (`ShipBuildDraft.Start`), closes the NPC dialog
  and opens the ship build window (`ShipBuildWindow`). The window shows the ship in a 3D view (`ShipPortrait`, with the
  ship character and the bow and engine parts of the ship row at the indexes of the build), a row for each part with
  arrows, a bar for each stat and the cost.
- A stat bar shows the value against the highest value that a choice of the parts of the ship gives (`maximumStats` of
  the converted ship table).
- The hull row and a part with one option in the ship row have no arrows.

`BoatInfoTests` pins a build start that the server sent.

**Gaps**

- The ship id, the description, the dock name, the position id and the part models are dropped. The 3D view comes from
  the converted tables, not from the model ids of the packet.
- The client finds the ship row by its name. A ship name that is not in the converted ship table gives no 3D view, full
  bars and arrows on every part; the client logs a warning.

## BoatPartUpdate (339)

`CMD_CM_ROLEBASE + 39` (`NetCommand.h:236`). Client to server. Writer: `BoatPartUpdateRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatPartUpdateRequest.cs`), encoder `ChangeShipBuildEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/ChangeShipBuildEncoder.cs`) for `ChangeShipBuildCommand`. Original client:
`CS_UpdateBoat` (`PacketCmd_CS.cpp:665-675`), sent from the part arrows of the build window
(`xShipFactory::UpdateShipPart`, `ShipFactory.cpp:391-406`).

**Payload:** `i8 headerIndex, i8 engineIndex, i8 cannonIndex, i8 equipmentIndex`. The original client sends the
current index of each part plus or minus 1. Its left arrow adds 1.

**Server:** `CharacterPrl.cpp:540-544`, `CCharBoat::Update` (`CharBoat.cpp:573-677`). With no construction in progress
the server sends the notice `GM_CHARBOAT_CPP_00016` ("Update:You have not build a boat! Please build boat!") and no
packet. Otherwise it wraps each index: below 0 is the last option, at or above the option count is the first option.
For a ship that is not upgradable the header and the engine stay at index 0. It answers with
[BoatUpdateInfo (839)](#boatupdateinfo-839).

**Our client:** an arrow of a part row (`ShipBuildPartRow.StepRequested`, then `ShipBuildWindow.PartStepRequested` and
`HudScreen.ShipBuildPartStepRequested`) calls `WorldScene.StepShipBuildPart`. `ShipBuildDraft.Step` sends the index of
the last build for each part, with -1 or +1 on the part of the arrow. The left arrow is -1. The server wraps the index,
so the client does not.

`BoatPartUpdateRequestTests` pins the bytes. `ServerConnectionTests` covers the command.

## BoatUpdateInfo (839)

`CMD_MC_ROLEBASE + 39` (`NetCommand.h:464`). Server to client. Reader: `BoatInfo`, as for
[BoatCreateInfo (838)](#boatcreateinfo-838).

**Payload:** as 838. The part flags are the wrapped indexes.

**To:** self.

**When sent:**

| Situation | Function | Part flags |
|---|---|---|
| The client sends [BoatPartUpdate (339)](#boatpartupdate-339) during a construction | `CCharBoat::Update` (`CharBoat.cpp:676`) | the wrapped indexes of the request |

**Our handling**

- `ShipBuildDecoder.DecodeChanged` makes `ShipBuildChangedEvent(ShipBuild)`, as for 838.
- `WorldScene.ChangeShipBuild` ignores it when the ship build window is closed. Otherwise `ShipBuildDraft.Change` sets
  the new build, and the window shows the new parts, the new 3D view and the new stats. The window compares the build
  with the first build of the construction (`ShipBuildDraft.StartBuild`, from 838), so the changes of all parts add
  up: each part row that is not at its first option is marked, each bar shows the change in green (gain) or red
  (loss), each changed stat shows its difference, and the cost shows its difference (red for more gold, green for
  less). A part that goes back to its first option shows no change.

`BoatInfoTests` and `ServerConnectionTests` pin a build change that the server sent (a header index of -1 wraps to
the last of three).

**Gaps**

- As for 838.

## BoatCreate (338)

`CMD_CM_ROLEBASE + 38` (`NetCommand.h:235`). Client to server. Writer: `BoatCreateRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatCreateRequest.cs`), encoder `BuildShipEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/BuildShipEncoder.cs`) for `BuildShipCommand`. Original client: `CS_CreateBoat`
(`PacketCmd_CS.cpp:613-624`), sent by the Yes button of the build window (`xShipFactory::Close`,
`ShipFactory.cpp:807-830`) after the name check (`CheckShipName`, 2 to 16 characters, legal name text).

**Payload:** `string name, i8 headerIndex, i8 engineIndex, i8 cannonIndex, i8 equipmentIndex`.

**Server:** `CharacterPrl.cpp:535-539`, `CCharBoat::MakeBoat` (`CharBoat.cpp:679-1048`).

- The refusals of `Create` apply again (`_00004` to `_00009`), and with no construction in progress the notice
  `_00017`. These keep the construction.
- A full bag (`_00012`), a full ship list (`_00019`), a name with fewer than 2 or more than 16 bytes (`_00020`), a name
  that `IsValidName` or the name filter refuses (`_00021`), not enough gold (`_00024`, "the ship needs <n> gold") and a
  database or setup failure (`_00018`, `_00022`, `_00023`, `_00025` to `_00032`) free the construction and send a notice.
- The indexes wrap as in `Update`.
- Success: the server takes the gold, saves the ship, puts the ship deed of the ship row (`sItemID`) in the bag and
  sends the bag (`SynKitbagNew`), then adds the ship to the player. It sends no other packet. The ship stays at the
  dock of the construction.

**Our client:** the Confirm button of the ship build window is off until the name has 2 to 16 characters
(`ShipBuildDraft.IsValidName`). The field takes 16 characters at most. Confirm or Enter raises `BuildRequested`, then
`HudScreen.ShipBuildRequested` calls `WorldScene.BuildShip`. It sends `BuildShipCommand` with the indexes of the last
build and closes the window with no cancel. A refusal is a system message ([chat.md](chat.md#system-message-517)).
The new deed shows in the bag. The new ship shows in the next launch list at the dock.

`BoatCreateRequestTests` pins the bytes. `ServerConnectionTests` covers the command.

**Gaps**

- The client checks only the length of the name. The server checks the letters and sends a notice. The window is
  closed then, and the player must start the build again at the NPC, as in the original client.
- A refusal that keeps the construction (`_00004` to `_00009`, `_00017`) leaves it on the server, because the client
  sends no cancel after Confirm. The original client sends 340 after each Yes and frees it. The next build at an NPC
  frees it too (`Create`).
- The server sends no packet for the new ship (see [CMD_MC_BOAT_ADD 843](#ship-add-843)). Until the next map entry the
  client has no own ship data for it, so its launch list row shows the Vessel Deed icon.

## BoatCancel (340)

`CMD_CM_ROLEBASE + 40` (`NetCommand.h:237`). Client to server. Writer: `BoatCancelRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatCancelRequest.cs`), encoder `CancelShipBuildEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/CancelShipBuildEncoder.cs`) for `CancelShipBuildCommand`. Original client:
`CS_CancelBoat` (`PacketCmd_CS.cpp:677-683`).

**Payload:** empty.

**Server:** `CharacterPrl.cpp:558-562`, `CCharBoat::Cancel` (`CharBoat.cpp:390-400`). With a construction in progress
it frees it and sends the notice `GM_CHARBOAT_CPP_00003` ("You have cancelled boat building!"). With no construction it
does nothing.

**Original client:** the No button sends it, and every hide of the build window in build mode sends it again
(`xShipFactory::__HideForm`, `ShipFactory.cpp:90-94`): after a Yes, after a No, and when a new 838 comes while the window
is open (`NetCreateBoat`, `NetProtocol.cpp:1629-1644`). After a Yes the server has no construction, so the cancel does
nothing. For a new 838 the cancel frees the new construction, and the part changes after it get the notice `_00016`.

**Our client:** Cancel, the close button, Escape (`WorldScene.StepBack`) and a change of the main character
(`HudScreen.CloseWindows`) close the window and raise `ShipBuildWindow.Cancelled`. `WorldScene.CancelShipBuild` sends
`CancelShipBuildCommand` while the player is in the world. Confirm closes the window with no cancel. A new 838 opens the
window again with no cancel.

`BoatCancelRequestTests` pins the bytes. `ServerConnectionTests` covers the command.

## Ship add (843)

`CMD_MC_ROLEBASE + 43` (`NetCommand.h:468`), `u32 boatId`. The client does not read it, as the original client does
not. The only writer is `CCharacter::BoatAdd(CCharacter&)` (`Character.cpp:6297-6305`), and no code calls it (the call
in `Player.cpp:280` is commented out). The other `BoatAdd(DWORD)` (`Character.cpp:6318-6332`), for a deed that a player
picks up, buys from a stall or gets in a trade, sends no packet. A ship build sends only the bag. So the server of the
reference build never sends 843, and a client that reads it gets no own ship data for a new ship.

## BerthList (841)

`CMD_MC_ROLEBASE + 41` (`NetCommand.h:466`). Server to client. Reader: `BerthList`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BerthList.cs`).

**Payload:** `u32 npcId, u8 listType, u8 count`, then `count` × `string name`. The list types are
`mission::BERTH_*_LIST` (`RoleCommon.h:267-273`): 0 trade, 1 launch, 2 bag, 3 repair, 4 salvage, 5 supply, 6 upgrade.
The name is the ship name and a state text, for example `"<name>  [Status\x1AGood]"` (`CPlayer::GetAllBerthBoat`,
`Player.cpp:191-232`). The original client copies 144 bytes at most (`PacketCmd_SC.cpp:2206-2220`).

**To:** self.

**When sent:**

| Situation | Function | listType | npcId | Ships in the list |
|---|---|---|---|---|
| Harbor NPC option "Set sail" | Lua `LuanchBerthList` (`MisSdk/NpcSdk.lua:909-914`), `lua_BoatBerthList` (`CharScript.cpp:3728-3765`), `CCharacter::BoatBerthList` (`Character.cpp:6250-6290`) | 1 launch | the NPC | all ships at the dock, also sunk ships (`GetAllBerthBoat`) |
| Harbor NPC option "Salvage Ship" | Lua `SalvageBerthList` (`NpcSdk.lua:922-926`), same path | 4 salvage | the NPC | sunk ships (`GetDeadBerthBoat`) |
| Harbor NPC trade, repair, refuel and upgrade options | Lua `TradeBerthList`, `RepairBerthList`, `SupplyBerthList`, `BoatLevelBerthList` (`NpcSdk.lua:903-938`), same path | 0, 3, 5, 6 | the NPC | live ships (`GetBerthBoat`) |
| Lua `BoatPackBagList` | `CCharacter::BoatPackBagList` (`Character.cpp:6345-6375`) | 2 bag | 0 | live ships |

- No ship at the dock: no list. The server sends the system notice `GM_CHARACTER_CPP_00072` instead
  (`Character.cpp:6268-6273`).
- `BoatBerthList` keeps the dock id and the launch position (`CPlayer::SetBerth`). The launch and the select that come
  after it read them.

**Our handling**

- `BerthListDecoder` (`src/OpenPKO.Client.LegacyBridge/Ships/BerthListDecoder.cs`) makes
  `DockListShownEvent(npcId, (DockListType)listType, ships)`. Each `DockShip` has the ship name and the state of
  its tag: Good is Ready, Worst is Damaged, Bad is LowFuel and Sunken is Sunk. The separator after "Status" is the
  full-width colon of the server text or the byte `0x1A`. A name with no known tag keeps all its text and has no state.
- `WorldScene.ShowDockList` closes the NPC dialog and opens the list window (`LaunchListWindow`) for list types 0, 1,
  3, 4, 5 and 6. It logs and ignores the bag list. The trade list shows also for one ship, with the title "Trade" and
  the action "Trade", and its pick starts the [sea trade](sea-trade.md#request-trade-308-with-the-trade-item-sub-command-309-ship-pick).
- `LaunchListEntry.Match` gives each row the first own ship with the same name that no earlier row took. The own ships
  are the ships of the map entry (`MapEnteredEvent.Ships`), in their order. Ship names are not unique, so the order
  is necessary.
- A row shows a render of the own ship (`ShipPortrait`), the name of its ship type from the ship table, the ship name
  and the state. A row with no own ship shows the icon of the Vessel Deed item (3988). The row of a sunk ship is grey
  and the player cannot select it, except in the salvage list.
- The window selects the first ship that can launch. Launch closes the window and sends
  [BoatLaunch (341)](#boatlaunch-341) with the row index. Cancel and the close button close it and send the request for
  the first page of the NPC dialog again (`WorldScene.ReopenNpcDialogPage`). The server does not answer a second
  option click on the page of an earlier option, so the client does not replay the old page. A change of the main
  character and a map entry close it with no packet.

`BerthListTests` pins a launch list that the server sent for one ship.

**Gaps**

- The bag list is not shown. The trade list sends the
  [ship pick of the sea trade](sea-trade.md#request-trade-308-with-the-trade-item-sub-command-309-ship-pick). The other
  lists send [BoatSelect (343)](#boatselect-343).
- The client knows the state words of the English server text only. A server in another language shows the full name
  and no state.
- A ship that the player builds after the map entry has no own ship data, so its row shows the Vessel Deed icon. The
  server sends no packet for a new ship ([Ship add (843)](#ship-add-843)). The client reads only the
  state list of `CMD_MC_ADD_ITEM_CHA` (see [skill-states.md](skill-states.md#additemcha-532)).
- The original client keeps the list open when the NPC dialog stays open. We close the NPC dialog and ask the server
  for its first page again when the player cancels the list.

## BoatLaunch (341)

`CMD_CM_ROLEBASE + 41` (`NetCommand.h:238`). Client to server. Writer: `BoatLaunchRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatLaunchRequest.cs`), encoder `LaunchShipEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/LaunchShipEncoder.cs`) for `LaunchShipCommand`. Original client: `CS_SelectBoat`
(`PacketCmd_CS.cpp:645-653`), sent from the launch list (`ShipFactory.cpp:1069-1096`).

**Payload:** `u32 npcId, u8 boatIndex`. boatIndex is the row of the last launch list.

**Server:** `CharacterPrl.cpp:563-579`.

- No reply when the NPC is not within 10 m of the controlled character (`SubMap::FindCharacter`,
  `SubMap.cpp:959-972`), when the bank is open, or when the Lua `IsSailNpc` returns 0.
- `BoatSelLuanch` (`Character.cpp:5800-5841`): a system notice when the bag is locked, when no ship is at the dock or
  when the index is out of range.
- `BoatLaunch` (`Character.cpp:5733-5797`): a system notice when a ship is out already, the ship is sunk
  (`"Boat <name> sunk, please rescure first!"`), the ship limit stops it, or the ship has no HP.
- Success: `BoatEnterMap` (`Character.cpp:5708-5730`), `SkillPopBoat` and `SkillInBoat` (`FightAble.cpp:1605-1666`).
  The client gets, in this order: a switch BeginSee 504 of the ship, a CHANGE_CHA NotiAction with the ship id, a
  switch EndSee 505 of the player's character, then the skill bag 510 and a PK_CTRL NotiAction of the ship.

**Our client:** the Launch button of the launch list (`LaunchListWindow.ShipSelected`, then
`HudScreen.DockShipSelected`) calls `WorldScene.SelectDockShip`. It sends `LaunchShipCommand(npcId, shipIndex)` with the
NPC id of the list. The client changes nothing until the server answers. The change of the main character comes with
the packets above.

**Gaps**

- The switch BeginSee 504 of a launched ship can carry a dead exist state, for example for a ship that sank and was
  salvaged. The original client ignores the exist state of a ship that becomes the main character
  (`NetProtocol.cpp:603`). `WorldScene.AddSwitchedCharacter` does the same: a switched ship is alive, also when the
  client kept the dead `Character` of the sunk ship.
- The original client removes the cloak glow before it sends (`ShipFactory.cpp:1084`). We have no cloak glow.

## BoatSelect (343)

`CMD_CM_ROLEBASE + 43` (`NetCommand.h:240`). Client to server. Writer: `BoatSelectRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatSelectRequest.cs`), encoder `SelectDockShipEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/SelectDockShipEncoder.cs`) for `SelectDockShipCommand`. Original client:
`CS_SelectBoatList` (`PacketCmd_CS.cpp:626-643`). For the trade list (type 0) it sends another packet; the other
list types send this one.

**Payload:** `u32 npcId, u8 listType, u8 boatIndex`. boatIndex is the row of the last [BerthList (841)](#berthlist-841)
of that type.

**Server:** `CharacterPrl.cpp:581-596`. No reply when the NPC is not within 10 m of the controlled character or when
the Lua `IsSailBoatNpc` returns 0. Then `CCharacter::BoatSelected` (`Character.cpp:5991`). Every outcome is a system
message ([chat.md](chat.md#system-message-517)).

| listType | Effect | Notices |
|---|---|---|
| 3 repair | At level above 10, takes `hp lost * 0.05 + level * 20` gold. Sets the HP to the maximum, sends [AttributeSync (509)](attributes.md) of the ship | `GM_CHARACTER_CPP_00077` "Boat <name> repaired, recover endurance <n> points!"; `_00075` no repair needed; `_00076` not enough gold |
| 4 salvage | Takes 1000 gold, clears `ATTR_BOAT_ISDEAD`, saves the ship | `_00090` "Boat <name> rescue succeed !"; `_00088` not enough gold |
| 5 supply | Takes `supply lost + level * 20` gold, sets the supply to the maximum, sends AttributeSync 509 of the ship | `_00081` "Boat <name> supplied, recover <n>!"; `_00079` no supply needed; `_00080` not enough gold |
| 6 upgrade | `BoatLevelUp` of the ship | `_00094`, `_00095` |
| other | none | `_00096` |

The salvage list holds sunk ships only (`GetDeadBerthBoat`). The other lists hold live ships (`GetBerthBoat`). A bad
index or no ship gives a notice and no change.

**Our client:** the action button of `LaunchListWindow` (title and button text follow the list type) raises
`ShipSelected(npcId, listType, shipIndex)`, then `HudScreen.DockShipSelected` calls `WorldScene.SelectDockShip`. The
launch list sends [BoatLaunch (341)](#boatlaunch-341). The repair, salvage, supply and upgrade lists send
`SelectDockShipCommand`. The window closes with no other change; the player opens the launch list again to see the new
ship state. A sunk ship is selectable in the salvage list only.

`BoatSelectRequestTests` pins the bytes. `ServerConnectionTests` covers the command.

**Gaps**

- The bag list is not shown, so the client sends no select for it. The trade list sends 308 with 309, not 343.
- The client does not refresh an open list after the server notice.

## BoatInfoRequest (344)

`CMD_CM_ROLEBASE + 44` (`NetCommand.h:241`). Client to server. Writer: `BoatInfoRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatInfoRequest.cs`), encoder `RequestShipInfoEncoder`
(`src/OpenPKO.Client.LegacyBridge/Ships/RequestShipInfoEncoder.cs`) for `RequestShipInfoCommand`. Original client:
`CS_GetBoatInfo` (`PacketCmd_CS.cpp:685`), sent by the ship button of the sail form (`CStartMgr::_evtShowBoatAttr`,
`UIStartForm.cpp:1805`). The handler closes the window when it is open and sends the packet only when it is closed.

**Payload:** empty.

**Server:** `CharacterPrl.cpp:545-557`. When the player has a launched ship (`IsLuanchOut`),
`CCharBoat::GetBoatInfo` (`CharBoat.cpp:515-542`) looks up the ship by its launch id and answers with
[BoatInfo (845)](#boatinfo-845). Otherwise the server sends the system notice `GM_CHARACTERPRL_CPP_00003`
("Your boat not in the ocean!") and no packet. When the lookup fails, it sends `GM_CHARBOAT_CPP_00015` and no packet.

**Our client:** a click on the ship portrait of `ShipFrame` raises `InfoRequested`. `HudScreen.ToggleShipInfo` closes
the ship info window when it is open. Otherwise it raises `ShipInfoRequested`, and `WorldScene.RequestShipInfo` sends
`RequestShipInfoCommand` while the ship is the main character.

## BoatInfo (845)

`CMD_MC_ROLEBASE + 45` (`NetCommand.h:470`). Server to client. Reader: `BoatInfo`
(`src/OpenPKO.Legacy.Protocol/Messages/Boats/BoatInfo.cs`, with `BoatInfoPart` and `BoatInfoStats`).

**Payload:** `u32 boatId, string name, string shipName, string description, string berth, u8 isUpgradable,
i16 positionId, u32 bodyModel, string bodyName`. If `isUpgradable` is not 0: `u8 headerFlag, u32 headerModel,
string headerName, u8 engineFlag, u32 engineModel, string engineName, 4 x u32 motorModel` (`BOAT_MAXNUM_MOTOR`).
Then `u8 cannonFlag, string cannonName, u8 equipmentFlag, string equipmentName`, and 12 x i32: money, min attack,
max attack, current endure, max endure, speed, distance, defence, current supply, max supply, consume, attack time,
then `i16 capacity`. `CCharBoat::SyncAttr` (`CharBoat.cpp:175-357`) writes it, `SC_BoatInfo`
(`PacketCmd_SC.cpp:2147-2197`) reads it.

**To:** self.

**When sent:**

| Situation | Function | boatId |
|---|---|---|
| The client sends [BoatInfoRequest (344)](#boatinforequest-344) with a launched ship | `CCharBoat::GetBoatInfo` (`CharBoat.cpp:515`) from `CharacterPrl.cpp:549` | the world id of the launched ship |
| The client views a ship item in the bag (`ViewItemInfo`, item type 43) | `Character.cpp:6986` | the world id of that ship |
| The client views a ship item of another player in a trade (`ViewItemInfo`) | `CCharBoat::GetTradeBoatInfo` (`CharBoat.cpp:544-571`) from `Character.cpp:7078` | the world id of that ship |

The create and update replies of a ship under construction use the same writer with opcodes 838 and 839
(`CharBoat.cpp:503, 676`): see [BoatCreateInfo (838)](#boatcreateinfo-838).

- All values come from the ship table and the part tables, not from the ship. The server adds the ship row and the
  rows of the header, the engine, the motors, the cannon and the equipment. Current endure and current supply are
  written equal to the max values (`CharBoat.cpp:204-209`).
- The attack time is the `sTime` column of the ship table, a `USHORT`.
- When a table row is missing, the server sends a system notice and no packet (`CharBoat.cpp:182-186, 214-218`).

**Our handling**

- `ShipInfoDecoder` (`src/OpenPKO.Client.LegacyBridge/Ships/ShipInfoDecoder.cs`) makes `ShipInfoReceivedEvent(BoatInfo)`
  with the ship id, the ship name, the ship type name, the attack, the speed, the attack range, the defence, the
  attack time (as the firing speed) and the cargo capacity. It drops the description, the dock name, the part names,
  the part models, the position id, the money, the consume and the endure and supply values.
- `WorldScene.OpenShipInfo` ignores the packet when the main character is not a ship or the ship id is not the id of
  the main character. Otherwise `ShipInfoWindow` opens with the ship state of the main character
  (durability, fuel, level, experience), the values of the packet (attack, defence, range, firing speed, speed,
  capacity) and the cargo of the ship. The firing speed is the raw attack time, with no unit, as the original ship
  builder shows it (`ShipFactory.cpp:676`, string "Firing Speed: %d").
- The ship info window closes at every change of the main character (`HudScreen.CloseWindows`), so it closes at a dock
  and at a map switch.
- The cargo comes from the kitbag of each ship in the map entry (`MapEnteredEvent.ShipCargo`) and from the bag
  changes whose world id is the ship. A bag change is a NotiAction KITBAG of the ship
  ([actions.md](actions.md)). The player can drag an item to another cargo slot (a move, a swap or a merge,
  ITEM_POS with the ship id), drag part of a stack with Shift held (a split) and drag an item out of the window to
  throw it. These are the same actions as for the bag, with the ship id as actor. The original allows them only
  while the ship is the main character, and the window opens only then. A throw of a ship deed (item type 43) asks
  whether to discard the deed for any stack size, as the original does (`UIEquipForm.cpp`, string 558).
- The original does not let the player drag an item between the bag and the cargo: the grid accepts only a drag from
  the sea trade buy grid (`UIGlobalVar.cpp`, `_evtDragToGoodsEvent`). Neither do we.

`BoatInfoTests` pins the layout of both variants and a ship info captured from the test server (an upgradable
ship with an empty request body). `ServerConnectionTests` pins the decoder on the same capture and the encoder.

**Gaps**

- The original window shows the live attributes of the ship (`xShipFactory::UpdateBoatAttr`,
  `ShipFactory.cpp:896-960`): attack, defence, range and speed with the bonuses of the ship level, and the cooldown
  as `100000 / ASPD`. We show the table values of 845, because the client does not keep the combat attributes of a
  ship. A ship with level bonuses shows lower values than the original, and the firing speed is the table value,
  not the cooldown of the live ship.
- The original window has a switch for the original ship values (`chkShip`) and shows the dock name. We show neither.
  The part names are commented out in the original window.
- 845 for a ship item in the bag or in a trade is not asked for by our client.
- The cargo operations that use an NPC, a bank, a stall, or the sea trade (`_evtDragToGoodsEvent`,
  `UIGlobalVar.cpp:211-380`) are not ported. The original has no move between the cargo and the bag of the
  character.

