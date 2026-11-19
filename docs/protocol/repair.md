# Item repair packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the NPC item repair: the repair start (546), the repair ask (23), the repair price (544) and the
  repair answer (24).
- The readers and the writers are pinned on bytes built by hand from the confirmed C++ source. No capture from the
  server pins them yet.
- `CMD_MC_ITEM_REPAIR_ASR` (545) has no sender in the server. The result of a repair comes in the bag sync, the
  attribute sync, the skill bag sync and the look sync, which the client already reads. The client does not read 545.
- The server keeps one "in repair" flag for each player (`CPlayer::SetInRepair`). The ask sets it, and only an answer
  clears it. While the flag is set, the server refuses each new ask. The client answers each price, also when the
  confirm box closes in a different way.

---

## Begin item repair (546)

**Type**

- S→C from the game server, opcode 546 (`CMD_MC_BEGIN_ITEM_REPAIR`). Reader: `BeginItemRepairNotice`
  (`Messages/Repair/BeginItemRepairNotice.cs`) through `ItemRepairStartDecoder`
  (`src/Top.Client.LegacyBridge/Repair/ItemRepairStartDecoder.cs`).

**Payload**

- No payload. Confirmed against `CCharacter::SynBeginItemRepair` (`Character.cpp:6712-6717`) and `SC_BeginItemRepair`
  (`PacketCmd_SC.cpp:2407-2411`).

**Server**

- `CCharacter::SynBeginItemRepair` is the only writer. It goes to self. `CPlayer::OpenRepair` (`Player.cpp:543-548`)
  calls it and keeps the NPC as the repairman. The Lua function `OpenRepair` (`lua_OpenRepair`,
  `CharScript.cpp:4373-4393`) calls `CPlayer::OpenRepair`. The scripts call `OpenRepair` in these situations:
  - An NPC dialog option with the function `OpenRepair` (`MisSdk/NpcSdk.lua:1511-1512`), for example "Repair" of
    the weapon seller (`MisScript/NpcScript01.lua:116`) and the other NPCs in `MisScript/NpcScript01.lua`,
    `NpcScript04.lua` and `NpcScript08.lua`.
  - A quest action with the function `OpenRepair` (`MisSdk/MissionSdk.lua:4112-4118`).
  - The same option in the NPC exploit add-on (`Addons/npcexploit.lua:255-256`).
- The server does not send a packet to end the state.

**Client**

- `ItemRepairStartDecoder` returns `ItemRepairStartedEvent`. `WorldScene.StartRepair` closes the NPC dialog and calls
  `HudScreen.StartRepair`. `HudScreen` starts `RepairState`, closes the NPC shop, opens the bag window if it is closed,
  sets `InventoryWindow.IsRepairing` and holds `WorldCursor.Repair`. An armed skill holds its own cursor in its
  place. When that hold ends, `HudScreen._Process` holds `WorldCursor.Repair` again.
- In the repair state, drag, double click and the item menu of the bag window are off. The tooltip of a bag item
  shows no equipped items for comparison.
- The state stays active after each repair. `HudScreen.EndRepair` ends it on these events: Esc
  (`WorldScene.StepBack`), a right click anywhere (`HudScreen._Input`, which stops the click over a UI control, so no
  item menu opens and no sale starts), a left click on the world (the click still does its normal action), an NPC
  dialog page, the NPC shop, the harbor list or the ship build window that opens, a map change
  (`HudScreen.CloseWindows`), a disconnect, and the exit of the HUD from the tree. The end releases the cursor and
  closes the bag window if the start opened it.
- **The original client** switches the main character to `CRepairState` (`NetBeginRepairItem`,
  `NetProtocol.cpp:2931-2943`, `STNpcTalk.cpp:134-151`), which opens the bag form and sets the cursor `stRepair`.

**Gaps**

- A start while the player is not standing in the world (map load) is dropped.

---

## Item repair ask (23)

**Type**

- C→S to the game server, opcode 23 (`CMD_CM_ITEM_REPAIR_ASK`). Writer: `ItemRepairAskRequest`
  (`Messages/Repair/ItemRepairAskRequest.cs`) through `RepairItemEncoder`
  (`src/Top.Client.LegacyBridge/Repair/RepairItemEncoder.cs`).

**Payload**

- `u32` world id, `u32` handle, `u8` place type, `u8` place id. Place type 1 is the equipment, and the place id is the
  link id of the slot. Place type 2 is the bag, and the place id is the bag slot. Confirmed against `CS_ItemRepairAsk`
  (`PacketCmd_CS.cpp:797-806`) and the handler (`CharacterPrl.cpp:894-902`).
- The original client writes the world id and the handle of the main character (`UIItemCommand.cpp:1838`,
  `UIItemCommand.cpp:1846`). The server reads both and does not use them.

**Server**

- `CCharacter::Cmd_ItemRepairAsk` (`CharacterCmd.cpp:2774-2828`) refuses with a system notice, in this order: the
  player is in repair already, the player is further than 600 cm from the repairman, the place is not valid
  (`CPlayer::SetRepairPosInfo`, `Player.cpp:518-541`: an equipment link out of range or with no item, or an empty bag
  slot), the item is not in the item table, the script has no `get_item_repair_money`. A player with no repairman gets
  no answer.
- The script `can_repair_item` (`calculate/functions.lua:2654-2690`) refuses with its own system notice: a maximum
  durability of 2500 or less, a full durability, too little gold, or an item type that is not in
  `Item_CanRepair_ID` (`calculate/variable.lua:808-827`). A refusal gets no price.
- Otherwise the server sends the price (544) and sets the "in repair" flag.

**Client**

- **Left click on a bag item or on an equipped item in the repair state:** `InventoryWindow` emits
  `ItemRepairRequested(place, slot)`. A click on an empty slot does nothing. `HudScreen` finds the item in the item
  table. An item with a type of 31 (Consumable) or more shows "Unable to repair {name}!" (text 675) as a toast and
  sends nothing, as the original client does (`UIItemCommand.cpp:1826-1830`). Otherwise `HudScreen` emits
  `ItemRepairRequested`, and `WorldScene.RepairItem` sends `RepairBagItemCommand` or
  `RepairEquippedItemCommand` with the world id and the handle of the main character. For an equipped item,
  `EquipmentMapper.ToLinkId` gives the link id.

**Gaps**

- The refusals of the server come as system notices and show as toasts.

---

## Item repair price (544)

**Type**

- S→C from the game server, opcode 544 (`CMD_MC_ITEM_REPAIR_ASK`). Reader: `ItemRepairAskNotice`
  (`Messages/Repair/ItemRepairAskNotice.cs`) through `ItemRepairAskDecoder`
  (`src/Top.Client.LegacyBridge/Repair/ItemRepairAskDecoder.cs`).

**Payload**

- `string` item name, `i32` gold. Confirmed against `Cmd_ItemRepairAsk` (`CharacterCmd.cpp:2822-2825`) and
  `SC_ItemRepairAsk` (`PacketCmd_SC.cpp:2413-2421`).

**Server**

- `Cmd_ItemRepairAsk` is the only writer (`CharacterCmd.cpp:2823`). It goes to self. The gold comes from the script
  `get_item_repair_money` (`calculate/functions.lua:2692-2713`), 1 or more.

**Client**

- `ItemRepairAskDecoder` returns `ItemRepairRequestedEvent(ItemName, Gold)`. `WorldScene` calls
  `HudScreen.ConfirmRepair`, which opens `RepairConfirmPopup` (`Features/Repair`). The box is a `ConfirmPopup`
  with "Repair {name}?" and a "Fees" row with the gold icon and the gold amount. If the bag window is closed,
  `HudScreen` answers no immediately.
- **The original client** opens a select box with text 559 (`CEquipMgr::ShowRepairMsg`, `UIEquipForm.cpp:1983-1988`).

**Gaps**

- None known.

---

## Item repair answer (24)

**Type**

- C→S to the game server, opcode 24 (`CMD_CM_ITEM_REPAIR_ASR`). Writer: `ItemRepairAnswerRequest`
  (`Messages/Repair/ItemRepairAnswerRequest.cs`) through `AnswerItemRepairEncoder`
  (`src/Top.Client.LegacyBridge/Repair/AnswerItemRepairEncoder.cs`).

**Payload**

- `u8` answer: 1 for yes, 0 for no. The server reads each value above 0 as yes. Confirmed against
  `CS_ItemRepairAnswer` (`PacketCmd_CS.cpp:808-814`) and the handler (`CharacterPrl.cpp:904-907`).

**Server**

- `CCharacter::Cmd_ItemRepairAnswer` (`CharacterCmd.cpp:2831-2908`) refuses with a system notice when the player is
  not in repair. For yes it checks the repairman, the 600 cm range, that the item did not change
  (`CPlayer::CheckRepairItem`) and `can_repair_item` again. Then `begin_repair_item`
  (`calculate/functions.lua:2715-2742`) takes the gold, sets the durability to the maximum and sends the system notice
  "Repair completed". The server then sends the bag sync and the attribute sync for a bag item, or the attribute, skill
  bag, skill state and look syncs for an equipped item. Each answer clears the "in repair" flag.

**Client**

- **Confirm in the box:** `HudScreen` emits `ItemRepairAnswered(true)`.
- **Cancel in the box, Esc in the box, or a close of the bag window while the box is open:** `HudScreen` emits
  `ItemRepairAnswered(false)` one time.
- `WorldScene` sends `AnswerItemRepairCommand(IsAccepted)`.

**Gaps**

- None known.
