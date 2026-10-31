# Boat packets

The harbor lists and the boat launch. The change of the main character is the NotiAction
[CHANGE_CHA (17)](actions.md#change_cha-17). The boat and the player's character appear and go with a switch BeginSee and EndSee (see
[view.md](view.md#characterbeginsee-504)). To dock, the client sends the [EntityEvent (345)](actions.md#entityevent-345)
of the dock character.

The legacy protocol calls a dock a berth (`CMD_MC_BERTH_LIST`, `BerthList`, `BerthListDecoder`). The client and the
client messages call it a dock (`DockListShownEvent`, `DockBoat`).

## BerthList (841)

`CMD_MC_ROLEBASE + 41` (`NetCommand.h:466`). Server to client. Reader: `BerthList`
(`src/Top.Legacy.Protocol/Messages/Boats/BerthList.cs`).

**Payload:** `u32 npcId, u8 listType, u8 count`, then `count` × `string name`. The list types are
`mission::BERTH_*_LIST` (`RoleCommon.h:267-273`): 0 trade, 1 launch, 2 bag, 3 repair, 4 salvage, 5 supply, 6 upgrade.
The name is the boat name and a state text, for example `"<name>  [Status\x1AGood]"` (`CPlayer::GetAllBerthBoat`,
`Player.cpp:191-232`). The original client copies 144 bytes at most (`PacketCmd_SC.cpp:2206-2220`).

**To:** self.

**When sent:**

| Situation | Function | listType | npcId | Boats in the list |
|---|---|---|---|---|
| Harbor NPC option "Set sail" | Lua `LuanchBerthList` (`MisSdk/NpcSdk.lua:909-914`), `lua_BoatBerthList` (`CharScript.cpp:3728-3765`), `CCharacter::BoatBerthList` (`Character.cpp:6250-6290`) | 1 launch | the NPC | all boats at the dock, also sunk boats (`GetAllBerthBoat`) |
| Harbor NPC option "Salvage Ship" | Lua `SalvageBerthList` (`NpcSdk.lua:922-926`), same path | 4 salvage | the NPC | sunk boats (`GetDeadBerthBoat`) |
| Harbor NPC trade, repair, refuel and upgrade options | Lua `TradeBerthList`, `RepairBerthList`, `SupplyBerthList`, `BoatLevelBerthList` (`NpcSdk.lua:903-938`), same path | 0, 3, 5, 6 | the NPC | live boats (`GetBerthBoat`) |
| Lua `BoatPackBagList` | `CCharacter::BoatPackBagList` (`Character.cpp:6345-6375`) | 2 bag | 0 | live boats |

- No boat at the dock: no list. The server sends the system notice `GM_CHARACTER_CPP_00072` instead
  (`Character.cpp:6268-6273`).
- `BoatBerthList` keeps the dock id and the launch position (`CPlayer::SetBerth`). The launch and the select that come
  after it read them.

**Our handling**

- `BerthListDecoder` (`src/Top.Client.LegacyBridge/Boats/BerthListDecoder.cs`) makes
  `DockListShownEvent(npcId, (DockListType)listType, boats)`. Each `DockBoat` has the boat name and the state of
  its tag: Good is Ready, Worst is Damaged, Bad is LowFuel and Sunken is Sunk. The separator after "Status" is the
  full-width colon of the server text or the byte `0x1A`. A name with no known tag keeps all its text and has no state.
- `WorldScene.ShowDockList` closes the NPC dialog and opens the list window (`LaunchListWindow`) for list types 1, 3, 4, 5
  and 6. It logs and ignores the trade and bag lists.
- `LaunchListEntry.Match` gives each row the first own boat with the same name that no earlier row took. The own boats
  are the boats of the map entry (`MapEnteredEvent.Boats`), in their order. Boat names are not unique, so the order
  is necessary.
- A row shows a render of the own boat (`BoatPortrait`), the name of its ship type from the ship table, the boat name
  and the state. A row with no own boat shows the icon of the Vessel Deed item (3988). The row of a sunk boat is grey
  and the player cannot select it, except in the salvage list.
- The window selects the first boat that can launch. Launch closes the window and sends
  [BoatLaunch (341)](#boatlaunch-341) with the row index. Cancel and the close button close it and send the request for
  the first page of the NPC dialog again (`WorldScene.ReopenNpcDialogPage`). The server does not answer a second
  option click on the page of an earlier option, so the client does not replay the old page. A change of the main
  character and a map entry close it with no packet.

`BerthListTests` pins a launch list that the server sent for one boat.

**Gaps**

- The trade and bag lists are not shown. The other lists send
  [BoatSelect (343)](#boatselect-343).
- The client knows the state words of the English server text only. A server in another language shows the full name
  and no state.
- A boat that the player builds after the map entry has no own boat data, so its row shows the Vessel Deed icon. The
  client does not read `CMD_MC_ADD_ITEM_CHA`.
- The original client keeps the list open when the NPC dialog stays open. We close the NPC dialog and ask the server
  for its first page again when the player cancels the list.

## BoatLaunch (341)

`CMD_CM_ROLEBASE + 41` (`NetCommand.h:238`). Client to server. Writer: `BoatLaunchRequest`
(`src/Top.Legacy.Protocol/Messages/Boats/BoatLaunchRequest.cs`), encoder `LaunchBoatEncoder`
(`src/Top.Client.LegacyBridge/Boats/LaunchBoatEncoder.cs`) for `LaunchBoatCommand`. Original client: `CS_SelectBoat`
(`PacketCmd_CS.cpp:645-653`), sent from the launch list (`ShipFactory.cpp:1069-1096`).

**Payload:** `u32 npcId, u8 boatIndex`. boatIndex is the row of the last launch list.

**Server:** `CharacterPrl.cpp:563-579`.

- No reply when the NPC is not within 10 m of the controlled character (`SubMap::FindCharacter`,
  `SubMap.cpp:959-972`), when the bank is open, or when the Lua `IsSailNpc` returns 0.
- `BoatSelLuanch` (`Character.cpp:5800-5841`): a system notice when the bag is locked, when no boat is at the dock or
  when the index is out of range.
- `BoatLaunch` (`Character.cpp:5733-5797`): a system notice when a boat is out already, the boat is sunk
  (`"Boat <name> sunk, please rescure first!"`), the boat limit stops it, or the boat has no HP.
- Success: `BoatEnterMap` (`Character.cpp:5708-5730`), `SkillPopBoat` and `SkillInBoat` (`FightAble.cpp:1605-1666`).
  The client gets, in this order: a switch BeginSee 504 of the boat, a CHANGE_CHA NotiAction with the boat id, a
  switch EndSee 505 of the player's character, then the skill bag 510 and a PK_CTRL NotiAction of the boat.

**Our client:** the Launch button of the launch list (`LaunchListWindow.BoatSelected`, then
`HudScreen.DockBoatSelected`) calls `WorldScene.SelectDockBoat`. It sends `LaunchBoatCommand(npcId, boatIndex)` with the
NPC id of the list. The client changes nothing until the server answers. The change of the main character comes with
the packets above.

**Gaps**

- The switch BeginSee 504 of a launched boat can carry a dead exist state, for example for a boat that sank and was
  salvaged. The original client ignores the exist state of a boat that becomes the main character
  (`NetProtocol.cpp:603`). `WorldScene.AddSwitchedCharacter` does the same: a switched boat is alive, also when the
  client kept the dead `Character` of the sunk boat.
- The original client removes the cloak glow before it sends (`ShipFactory.cpp:1084`). We have no cloak glow.

## BoatSelect (343)

`CMD_CM_ROLEBASE + 43` (`NetCommand.h:240`). Client to server. Writer: `BoatSelectRequest`
(`src/Top.Legacy.Protocol/Messages/Boats/BoatSelectRequest.cs`), encoder `SelectDockBoatEncoder`
(`src/Top.Client.LegacyBridge/Boats/SelectDockBoatEncoder.cs`) for `SelectDockBoatCommand`. Original client:
`CS_SelectBoatList` (`PacketCmd_CS.cpp:626-643`). For the trade list (type 0) it sends another packet; the other
list types send this one.

**Payload:** `u32 npcId, u8 listType, u8 boatIndex`. boatIndex is the row of the last [BerthList (841)](#berthlist-841)
of that type.

**Server:** `CharacterPrl.cpp:581-596`. No reply when the NPC is not within 10 m of the controlled character or when
the Lua `IsSailBoatNpc` returns 0. Then `CCharacter::BoatSelected` (`Character.cpp:5991`). Every outcome is a system
notice that the client shows as a toast (`ServerNoticeReceivedEvent`).

| listType | Effect | Notices |
|---|---|---|
| 3 repair | At level above 10, takes `hp lost * 0.05 + level * 20` gold. Sets the HP to the maximum, sends [AttributeSync (509)](attributes.md) of the boat | `GM_CHARACTER_CPP_00077` "Boat <name> repaired, recover endurance <n> points!"; `_00075` no repair needed; `_00076` not enough gold |
| 4 salvage | Takes 1000 gold, clears `ATTR_BOAT_ISDEAD`, saves the boat | `_00090` "Boat <name> rescue succeed !"; `_00088` not enough gold |
| 5 supply | Takes `supply lost + level * 20` gold, sets the supply to the maximum, sends AttributeSync 509 of the boat | `_00081` "Boat <name> supplied, recover <n>!"; `_00079` no supply needed; `_00080` not enough gold |
| 6 upgrade | `BoatLevelUp` of the boat | `_00094`, `_00095` |
| other | none | `_00096` |

The salvage list holds sunk boats only (`GetDeadBerthBoat`). The other lists hold live boats (`GetBerthBoat`). A bad
index or no boat gives a notice and no change.

**Our client:** the action button of `LaunchListWindow` (title and button text follow the list type) raises
`BoatSelected(npcId, listType, boatIndex)`, then `HudScreen.DockBoatSelected` calls `WorldScene.SelectDockBoat`. The
launch list sends [BoatLaunch (341)](#boatlaunch-341). The repair, salvage, supply and upgrade lists send
`SelectDockBoatCommand`. The window closes with no other change; the player opens the launch list again to see the new
boat state. A sunk boat is selectable in the salvage list only.

`BoatSelectRequestTests` pins the bytes. `ServerConnectionTests` covers the command.

**Gaps**

- The trade list and the bag list are not shown, so the client sends no select for them.
- The client does not refresh an open list after the server notice.

## BoatInfoRequest (344)

`CMD_CM_ROLEBASE + 44` (`NetCommand.h:241`). Client to server. Writer: `BoatInfoRequest`
(`src/Top.Legacy.Protocol/Messages/Boats/BoatInfoRequest.cs`), encoder `RequestBoatInfoEncoder`
(`src/Top.Client.LegacyBridge/Boats/RequestBoatInfoEncoder.cs`) for `RequestBoatInfoCommand`. Original client:
`CS_GetBoatInfo` (`PacketCmd_CS.cpp:685`), sent by the ship button of the sail form (`CStartMgr::_evtShowBoatAttr`,
`UIStartForm.cpp:1805`). The handler closes the window when it is open and sends the packet only when it is closed.

**Payload:** empty.

**Server:** `CharacterPrl.cpp:545-557`. When the player has a launched boat (`IsLuanchOut`),
`CCharBoat::GetBoatInfo` (`CharBoat.cpp:515-542`) looks up the boat by its launch id and answers with
[BoatInfo (845)](#boatinfo-845). Otherwise the server sends the system notice `GM_CHARACTERPRL_CPP_00003`
("Your boat not in the ocean!") and no packet. When the lookup fails, it sends `GM_CHARBOAT_CPP_00015` and no packet.

**Our client:** a click on the boat portrait of `BoatFrame` raises `InfoRequested`. `HudScreen.ToggleShipInfo` closes
the ship info window when it is open. Otherwise it raises `ShipInfoRequested`, and `WorldScene.RequestShipInfo` sends
`RequestBoatInfoCommand` while the boat is the main character.

## BoatInfo (845)

`CMD_MC_ROLEBASE + 45` (`NetCommand.h:470`). Server to client. Reader: `BoatInfo`
(`src/Top.Legacy.Protocol/Messages/Boats/BoatInfo.cs`, with `BoatInfoPart` and `BoatInfoStats`).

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
| The client sends [BoatInfoRequest (344)](#boatinforequest-344) with a launched boat | `CCharBoat::GetBoatInfo` (`CharBoat.cpp:515`) from `CharacterPrl.cpp:549` | the world id of the launched boat |
| The client views a boat item in the bag (`ViewItemInfo`, item type 43) | `Character.cpp:6986` | the world id of that boat |
| The client views a boat item of another player in a trade (`ViewItemInfo`) | `CCharBoat::GetTradeBoatInfo` (`CharBoat.cpp:544-571`) from `Character.cpp:7078` | the world id of that boat |

The create and update replies of a boat under construction use the same writer with opcodes 838 and 839
(`CharBoat.cpp:503, 676`).

- All values come from the ship table and the part tables, not from the boat. The server adds the ship row and the
  rows of the header, the engine, the motors, the cannon and the equipment. Current endure and current supply are
  written equal to the max values (`CharBoat.cpp:204-209`).
- The attack time is the `sTime` column of the ship table, a `USHORT`.
- When a table row is missing, the server sends a system notice and no packet (`CharBoat.cpp:182-186, 214-218`).

**Our handling**

- `BoatInfoDecoder` (`src/Top.Client.LegacyBridge/Boats/BoatInfoDecoder.cs`) makes `BoatInfoReceivedEvent(BoatInfo)`
  with the boat id, the boat name, the ship type name, the attack, the speed, the attack range, the defence, the
  attack time (as the firing speed) and the cargo capacity. It drops the description, the dock name, the part names,
  the part models, the position id, the money, the consume and the endure and supply values.
- `WorldScene.OpenShipInfo` ignores the packet when the main character is not a boat or the boat id is not the id of
  the main character. Otherwise `ShipInfoWindow` opens with the boat state of the main character
  (durability, fuel, level, experience), the values of the packet (attack, defence, range, firing speed, speed,
  capacity) and the cargo of the boat. The firing speed is the raw attack time, with no unit, as the original ship
  builder shows it (`ShipFactory.cpp:676`, string "Firing Speed: %d").
- The ship info window closes at every change of the main character (`HudScreen.CloseWindows`), so it closes at a dock
  and at a map switch.
- The cargo comes from the kitbag of each boat in the map entry (`MapEnteredEvent.BoatCargo`) and from the bag
  changes whose world id is the boat. A bag change is a NotiAction KITBAG of the boat
  ([actions.md](actions.md)). The player can drag an item to another cargo slot (a move, a swap or a merge,
  ITEM_POS with the boat id), drag part of a stack with Shift held (a split) and drag an item out of the window to
  throw it. These are the same actions as for the bag, with the boat id as actor. The original allows them only
  while the boat is the main character, and the window opens only then. A throw of a boat deed (item type 43) asks
  whether to discard the deed for any stack size, as the original does (`UIEquipForm.cpp`, string 558).
- The original does not let the player drag an item between the bag and the cargo: the grid accepts only a drag from
  the sea trade buy grid (`UIGlobalVar.cpp`, `_evtDragToGoodsEvent`). Neither do we.

`BoatInfoTests` pins the layout of both variants and a boat info captured from the test server (an upgradable
boat with an empty request body). `ServerConnectionTests` pins the decoder on the same capture and the encoder.

**Gaps**

- The original window shows the live attributes of the boat (`xShipFactory::UpdateBoatAttr`,
  `ShipFactory.cpp:896-960`): attack, defence, range and speed with the bonuses of the boat level, and the cooldown
  as `100000 / ASPD`. We show the table values of 845, because the client does not keep the combat attributes of a
  boat. A boat with level bonuses shows lower values than the original, and the firing speed is the table value,
  not the cooldown of the live boat.
- The original window has a switch for the original ship values (`chkShip`) and shows the dock name. We show neither.
  The part names are commented out in the original window.
- 845 for a boat item in the bag or in a trade is not asked for by our client.
- The cargo operations that use an NPC, a bank, a stall, or the sea trade (`_evtDragToGoodsEvent`,
  `UIGlobalVar.cpp:211-380`) are not ported. The original has no move between the cargo and the bag of the
  character.

