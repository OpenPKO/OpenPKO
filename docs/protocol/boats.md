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
- `WorldScene.ShowDockList` closes the NPC dialog and opens the launch list (`LaunchListWindow`) for list type 1. It
  logs and ignores the other types.
- `LaunchListEntry.Match` gives each row the first own boat with the same name that no earlier row took. The own boats
  are the boats of the map entry (`MapEnteredEvent.Boats`), in their order. Boat names are not unique, so the order
  is necessary.
- A row shows a render of the own boat (`BoatPortrait`), the name of its ship type from the ship table, the boat name
  and the state. A row with no own boat shows the icon of the Vessel Deed item (3988). The row of a sunk boat is grey
  and the player cannot select it.
- The window selects the first boat that can launch. Launch closes the window and sends
  [BoatLaunch (341)](#boatlaunch-341) with the row index. Cancel, the close button, a change of the main character and
  a map entry close it with no packet.

`BerthListTests` pins a launch list that the server sent for one boat.

**Gaps**

- The trade, bag, repair, salvage, supply and upgrade lists are not shown. The select that they need,
  `CMD_CM_BOAT_SELECT` 343, is not written.
- The client knows the state words of the English server text only. A server in another language shows the full name
  and no state.
- A boat that the player builds after the map entry has no own boat data, so its row shows the Vessel Deed icon. The
  client does not read `CMD_MC_ADD_ITEM_CHA`.
- The original client keeps the list open when the NPC dialog stays open. We close the NPC dialog.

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
`HudScreen.LaunchBoatSelected`) calls `WorldScene.LaunchBoat`. It sends `LaunchBoatCommand(npcId, boatIndex)` with the
NPC id of the list. The client changes nothing until the server answers. The change of the main character comes with
the packets above.

**Gaps**

- The original client removes the cloak glow before it sends (`ShipFactory.cpp:1084`). We have no cloak glow.
