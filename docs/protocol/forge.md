# Forge packets

See [README.md](README.md) for the file path conventions. `forge.lua` and `variable.lua` are
`server/GameServer/resource/script/calculate/forge.lua` and `.../variable.lua`.

## Summary

- This file covers the six Blacksmith options of the NPC dialog: Forge, Socket, Combine, Effectiveness, Equipment
  Upgrade and Gem Extraction. The packets are the six begin commands (834, 835, 836, 837, 849, 872), the ask (25),
  the cost (548), the answer (26) and the result (549).
- The server calls the work of all six options the forge: the forge packets, the forge NPC and state 101 "Forging".
  The client messages (`src/OpenPKO.Client.Messages/Forge`) and the bridge (`src/OpenPKO.Client.LegacyBridge/Forge`) use
  the same word. `ForgeKind` is the option. The NPC window and its parts are the Blacksmith window
  (`src/OpenPKO.Client/Features/Blacksmith`).
- One flow for all six: the NPC option makes the server send a begin command, the client opens the Blacksmith window,
  the player puts bag items into its slots and sends the ask. The server sends the cost (548), the client asks the
  player and sends the answer, and the server sends the result (549). Combine has no cost: the server answers the
  ask itself.
- 549 has two body forms with no marker: the long form (6 bytes) is a result, sent to self and to the players near;
  the short form (2 bytes) is a rejection, sent to self. The reader tells them apart by the body length.
- The server keeps the forge NPC after a rejection and accepts a new ask with no new begin. So the window stays open
  after a rejection.
- The readers and the writers are pinned on bytes built by hand from the confirmed C++ source. No capture from the
  server pins them yet.
- A check on the live server with the client confirmed:
  - The begin, the cost and the long result of all six options. The window opened, the cost confirm showed the server
    gold, and the window closed on the result.
  - The cost values: Socket 50,000 for an item with no socket, Forge 100,000 for forge level 0, Gem Extraction 10,000
    for one level 1 gem, Effectiveness 10,000 for level 0 and 40,000 for level 1, Equipment Upgrade 100,000.
  - The long result goes to the players near: a second client near the NPC got the long form, result 1, with the
    world id of the player.
  - A cell of count 1 from a stack of 2 (strengthening scroll, gem composition scroll) is accepted.
  - A wrong item (an armour gem in a Forge with a sword) gets the notice "Gem and forging item does not match" and the
    short form. A second ask after it, with no new begin, gets the cost.
  - Answer no and a close during the Forge progress take no gold and change no item.
  - No bag sync of type 10 or 11 came for the six options.
- The failure results (Forge, Combine and Effectiveness) were not seen live. Their rows below come from the code.

| Kind | NPC option | Lua call | Begin | Type | `can_*` / money / `begin_*` |
|---|---|---|---|---|---|
| Forge | Forge | `OpenForge` | 835 | 1 | `can_forge_item`, `get_item_forge_money`, `begin_forge_item` |
| Combine | Combine | `OpenUnite` | 836 | 2 | `can_unite_item`, `get_item_unite_money`, `begin_unite_item` |
| Socket | Socket | `OpenMilling` | 837 | 3 | `can_milling_item`, `get_item_milling_money`, `begin_milling_item` |
| Effectiveness | Effectiveness | `OpenUpgrade` | 834 | 5 | `can_upgrade_item`, `get_item_upgrade_money`, `begin_upgrade_item` |
| Equipment Upgrade | Equipment Upgrade | `OpenItemTiChun` | 849 | 7 | `can_tichun_item`, `get_item_tichun_money`, `begin_tichun_item` |
| Gem Extraction | Gem Exctraction (the script spelling) | `OpenGetStone` | 872 | 9 | `can_getstone_item`, `get_item_getstone_money`, `begin_getstone_item` |

The bridge maps the kind to the type in `ForgeKindMapper` (`src/OpenPKO.Client.LegacyBridge/Forge`). The server
also accepts types 4, 6, 8 and 10 (fusion, fairy rebirth, energy, tool repair). The client sends none of them.

### Server state

- `CPlayer::Open*` (`Player.cpp:550-725`) keeps the NPC as the forge NPC (`m_pCForgeman`), sends the begin command
  and adds state 101 "Forging" (`SSTATE_FORGE`, `ForgeAction`, `Character.h:257`). Only a new login clears the forge
  NPC. No rejection, answer or close clears it.
- `m_bInForge` ("a cost is pending") is set when an ask passes all checks (`CharacterCmd.cpp:3063`) and cleared by
  each answer (`CharacterCmd.cpp:3703`, `3717`). An ask or an `Open*` while it is set gets "Previous request not
  done".
- The server keeps no window type. It does not check the ask type against the begin command, and it does not check
  state 101.
- `CCharacter::DoForgeLikeScript` (`Character.cpp:1291-1331`) calls the Lua functions with the character, then for
  each of the 5 groups the cell count and the cells. The value is the last Lua return value as a number: nil and no
  value give 0.

---

## Begin commands (834, 835, 836, 837, 849, 872)

**Type**

- S→C from the game server: 834 `CMD_MC_BEGIN_ITEM_UPGRADE`, 835 `CMD_MC_BEGIN_ITEM_FORGE`, 836
  `CMD_MC_BEGIN_ITEM_UNITE`, 837 `CMD_MC_BEGIN_ITEM_MILLING`, 849 `CMD_MC_BEGIN_ITEM_PURIFY`, 872
  `CMD_MC_BEGIN_GET_STONE`. Reader: `BeginForgeNotice` (`Messages/Forge/BeginForgeNotice.cs`) through
  `ForgeOpenDecoder.For(kind)` (`src/OpenPKO.Client.LegacyBridge/Forge/ForgeOpenDecoder.cs`).

**Payload**

- No payload (`SynBeginItemUpgrade`, `SynBeginItemForge`, `SynBeginItemUnite`, `SynBeginItemMilling`,
  `SynBeginItemPurify`, `SynBeginGetStone`, `Character.cpp:6719-6818`).

**Server**

- Each `SynBegin*` is the only writer of its opcode. It goes to self. `CPlayer::OpenForge`, `OpenUnite`,
  `OpenMilling`, `OpenUpgrade`, `OpenPurify` and `OpenGetStone` call it, after they set the forge NPC, and then add
  state 101. If a cost is pending, `Open*` sends only the notice "Previous request not done" and no begin.
- The Lua functions of the table above call `Open*` (`CharScript.cpp:4395-4703`). The NPC dialog options call the Lua
  functions (`MisSdk/NpcSdk.lua:1503-1530`): Goldie (`r_trade01`, `MisScript/NpcScript01.lua:111-121`), and other
  NPCs with some of the options (`r_talk53`, `r_talk55`, `r_talk73`, `star_talk02`, `dream_talk19`, `dream_talk35`).
  No quest action calls them.
- The server does not close the NPC dialog.

**Client**

- `ForgeOpenDecoder` returns `ForgeOpenedEvent(kind)`. `WorldScene.OpenBlacksmith` keeps the NPC of the
  NPC dialog as the NPC of the window, closes the NPC dialog, opens `BlacksmithSession` and calls
  `HudScreen.OpenBlacksmith`. A Blacksmith window that is still open closes with no packet: its cancel (25, sure 0)
  would come after the new `Open*` and remove the new state 101. The HUD ends the repair state, closes the
  NPC shop, the sea trade and the black market windows, opens the bag window, and opens `BlacksmithWindow` at the
  left of the bag window.
- The window closes on its close button, Esc (`WorldScene.StepBack`), a walk out of the NPC dialog range, the close
  talk (803) of the same NPC, a disconnect, and when the NPC shop, the sea trade, the black market or the repair state
  opens.
- **The original client** opens the forge form (835, 837), the make-equip form (834, 836) or the purify form (849,
  872), each with the bag form.

**Gaps**

- A begin while the player is not standing in the world (map load) is dropped.

---

## Item forge ask (25)

**Type**

- C→S to the game server, opcode 25 (`CMD_CM_ITEM_FORGE_ASK`). Writer: `ItemForgeAskRequest`
  (`Messages/Forge/ItemForgeAskRequest.cs`) through `SubmitForgeItemsEncoder` for
  `SubmitForgeItemsCommand` and `CancelForgeCommand`.

**Payload**

- `u8` sure. Sure 0 ends the packet.
- Else `u8` type, then 5 groups (`defMAX_ITEM_FORGE_GROUP`). Each group: `u16` cell count, then for each cell `u16`
  bag slot and `u16` count. Server reader: `CharacterPrl.cpp:916-941`.
- The client sends one group for each slot of the window, in the slot order, each with one cell of count 1, and then
  empty groups (count 0) up to 5. A cell of a stack also has count 1.
- The original purify form writes 3 shorts (0, 0, 0) for each empty group (`PacketCmd_CS.cpp:902-934`). The server
  reads only the count of each group, so both forms give the same groups.

**Server**

- **Sure 0** (`CharacterPrl.cpp:918-922`): the server removes state 101 and sends nothing.
- **`Cmd_ItemForgeAsk`** (`CharacterCmd.cpp:2915-3102`). Each rejection sends the short 549 (`u8` type, `u8` 0) to
  self and removes state 101: a bag password lock, a book read, a pending cost ("Previous request not done"), no
  forge NPC, a forge NPC further than 6 m ("Too far!"), a cell with no item or with too few items, a locked item in
  the first cell of a group, a missing `can_*` or money function or a Lua error, and `can_*` that gives 0. The Lua
  `can_*` sends its own notice first, for example "Gem and forging item does not match", "Fusion requires Equipment
  Stabilizer", "Please use Blacksmith's Pliers" or "You need at least 1 slot in your inventory".
- A stall or a trade ("Request failed!") and a type that is not 1 to 10 ("Operation type error!") send no 549 and keep
  state 101.
- When all checks pass, the server sets the pending cost. A money value of 0 (Combine) makes it call
  `Cmd_ItemForgeAnswer(true)` at once: no 548, and the result of that answer is the reply to the ask. Else it sends
  548.
- Money: Forge (1 + forge level) × 100000 (`forge.lua:356-369`); Socket (sockets + 1) × 50000
  (`Server.Socket.Cost`); Effectiveness (level + 1)² × 10000 (`Server.Equipment.Upgrade.Cost`); Equipment Upgrade
  100000 (`Upgrade.Money`); Gem Extraction (the sum of the 3 socket levels) × 10000. Combine: 0, but
  `begin_unite_item` takes 5000 gold.
- The checks of each `can_*` are in `forge.lua`: Forge `199-266`, Combine `14-64`, Socket `1163-1221`, Effectiveness
  `1619-1671`, Equipment Upgrade `2066-2109`, Gem Extraction `2435-2507`. The server runs them again in the answer.

**Client**

- **The action button** of the window. `BlacksmithSession.Submit` sends `SubmitForgeItemsCommand(kind, bag
  slots)` for all kinds except Combine. For Combine it opens the client confirm first ("Combine {gem}?" and "If the
  combine fails, the scroll and both gems are lost."), and Yes sends the ask. No closes only the confirm and sends
  nothing.
- The button is on only when each slot has an item. For Gem Extraction it is also off when the socket of the pliers
  has no gem or the bag has no free slot, with a hint under the change rows (see Gaps of 549).
- **Each close of the window** sends `CancelForgeCommand` (sure 0), as the original client does. A close while
  the cost confirm is open or during the Forge progress sends the answer no (26) first. A close while the Combine
  confirm is open sends only the cancel. Esc in a confirm (`BlacksmithConfirmPopup`) is a close of the window, not
  the No button.
- The client checks only the item type of each slot: the equipment types of `Item_CanJinglian_ID`
  (`variable.lua:830-849`), attribute gem 49, refining gem 50, stabilizer 51, catalyst 52, composition scroll 47, gem
  49 or 50, strengthening scroll 62, strengthening crystal 63, upgrade stone 41, and the pliers 1020, 6870 and 6871
  (`BlacksmithSession`). The server notices report all other errors.
- **The original client** sends the ask from the forge form and keeps the form open. The make-equip and purify forms
  close after the ask, so they send the cancel at once after the ask.

**Gaps**

- None known.

---

## Item forge cost (548)

**Type**

- S→C from the game server, opcode 548 (`CMD_MC_ITEM_FORGE_ASK`). Reader: `ItemForgeAskNotice`
  (`Messages/Forge/ItemForgeAskNotice.cs`) through `ForgeCostDecoder`.

**Payload**

- `u8` type, `i32` gold (`CharacterCmd.cpp:3072-3074`).

**Server**

- `Cmd_ItemForgeAsk` is the only writer (`CharacterCmd.cpp:3069-3076`). It goes to self after all checks pass and the
  money is not 0. Types 1, 3, 5, 7 and 9 get it. Type 2 never gets it.

**Client**

- `ForgeCostDecoder` returns `ForgeCostAskedEvent(kind, cost)`, or `null` for a type with no kind.
  `WorldScene.ReceiveForgeCost` gives it to `BlacksmithSession.ReceiveCost`, and the window opens the cost
  confirm: a `ConfirmPopup` with one question for each kind ("Forge {item} for {gold} gold?", "Add a socket to {item}
  for {gold} gold?", "Strengthen {item} for {gold} gold?", "Upgrade {item} for {gold} gold?", "Extract a gem from
  {item} for {gold} gold?"). `{item}` is the name of the main item as the item tooltip shows it.
- A cost that the session does not wait for (the window is closed, or another kind) gets the answer no at once, so
  that the server clears the pending cost.
- The window shows no cost and no success chance. The server is the only source of the cost, and no packet gives the
  chance.
- **The original client** shows text 568 "Need to spend: %dG\nAre you sure?" in the forge form (type 1) or the
  make-equip form (all other types). Its forms also show a cost label from client constants, which does not agree with
  the server for Combine and Equipment Upgrade.

**Gaps**

- The Gem Extraction cost counts the levels of all 3 sockets, but the extraction takes one level from one socket.

---

## Item forge answer (26)

**Type**

- C→S to the game server, opcode 26 (`CMD_CM_ITEM_FORGE_ASR`). Writer: `ItemForgeAnswerRequest`
  (`Messages/Forge/ItemForgeAnswerRequest.cs`) through `AnswerForgeCostEncoder`.

**Payload**

- `u8` answer: 1 yes, 0 no. The server reads each value above 0 as yes (`CharacterPrl.cpp:969-972`).

**Server**

- `Cmd_ItemForgeAnswer` (`CharacterCmd.cpp:3556-3719`) uses the type and the cells of the last ask. It rejects with
  the short 549 for: a bag password lock, a book read, no pending cost ("No request!"), no forge NPC, a forge NPC
  further than 6 m, the answer no, changed cells, and `can_*` that gives 0. A stall or a trade sends no 549 and keeps
  the pending cost.
- Else it runs `begin_*`, sends the bag sync (type 1) and the attribute sync, and then 549. Each path except the stall
  or trade path clears the pending cost.

**Client**

- Yes on the cost confirm sends `AnswerForgeCostCommand(true)`, except for Forge: Yes starts a 10 s progress
  (`FORGE_PRO_TIME` of the original client), the slots lock, and the answer yes goes at the end
  (`BlacksmithSession.TickForging`). A close during the progress sends the answer no.
- No on the cost confirm sends the answer no and then the cancel (25, sure 0), and the window closes.

**Gaps**

- None known.

---

## Item forge result (549)

**Type**

- S→C from the game server, opcode 549 (`CMD_MC_ITEM_FORGE_ASR`). Reader: `ItemForgeAnswerNotice`
  (`Messages/Forge/ItemForgeAnswerNotice.cs`) through `ForgeResultDecoder`.

**Payload**

- Long form, 6 bytes: `u32` character id, `u8` type, `u8` result (`CharacterCmd.cpp:3697-3700`).
- Short form, 2 bytes: `u8` type, `u8` 0 (`CharacterCmd.cpp:3096-3098`, `3712-3714`).
- Only the body length tells the forms apart. The reader reads a 2-byte body as the short form.

**Server**

- Short form, to self: each rejection of the ask (25) and of the answer (26), the answer no, and a `begin_*` that gives
  0.
- Long form, to self and to the players near (eyeshot): the answer, when `begin_*` gives a value that is not 0. The
  result is the low byte of that value. The long form never has result 0.

| Type | Lua result (from the code) | Sent |
|---|---|---|
| 1 Forge | 1 success, 2 failure | long |
| 2 Combine | 1 success, 2 failure | long |
| 3 Socket | 1 success (the script has a chance of 1.0, so 2 does not occur) | long |
| 5 Effectiveness | 1 success; no value on failure (`forge.lua:1729`), read as 0 | long on success, **short (5, 0) on failure** |
| 7 Equipment Upgrade | 1 in all cases after the checks | long |
| 9 Gem Extraction | 1 in all cases after the checks | long |

- Before 549, the server sends the bag sync and the attribute sync, and the Lua functions send their notices:
  - Forge failure: "Sorry, forging failed. Your equipments is still intact and you only lost the gems."
  - Combine failure: "Sorry, the combination has failed and the gems has vanished." Combine success has no notice.
  - Socket: "Fusion successful. Obtain new socket in equipment."
  - Effectiveness: "Equipment upgrade successful." or "Equipment upgrade failed. Better luck next time!". A success
    also refreshes the character: the server sends the append look (547) for the players near.
  - Equipment Upgrade: "System takes 100000 gold, remain: N", a bag sync type 9 with the new item and "System gives 1
    [name] item!", and a world notice "Congratulations, player X upgraded [A] with [B] and obtained [C]."
  - Gem Extraction: "System takes N gold, remain: M", then a bag sync type 9 with the gem and "System gives 1 [gem]
    item!".
- None of the six types sends the bag sync types 10 (`enumSYN_KITBAG_FORGES`) or 11 (`enumSYN_KITBAG_FORGEF`). Only
  the old forge (335), the life skill ask and the GM command `forge` send them.

**Client**

- `ForgeResultDecoder` returns `ForgeFinishedEvent(characterId, kind, outcome)` for the long form, with
  `Success` for 1, `Failure` for 2 and `Unknown` for each other value. It returns `ForgeRejectedEvent(kind)` for
  the short form, and `null` for a type with no kind.
- `WorldScene.ReceiveForgeResult` plays effect 345 (success) or 346 (failure) on the character with that world id
  when it is in sight, for each kind except Equipment Upgrade and Gem Extraction. `Unknown` plays no effect. When the
  result is for the own character and the open window has the same kind, the window closes and sends the cancel (25,
  sure 0).
- `WorldScene.ReceiveForgeRejection`: the window stays open and goes back to the item stage, so the player can
  change the items and ask again. The server notice (517) shows the reason in the System channel of the chat. The bag
  sync clears a slot whose bag slot no longer holds its item.
- A bag sync of type 10 or 11 writes "Forging successful [{name} x {count}]!" or "Forging failed [{name} x {count}]!"
  in the System channel for each bag slot whose count goes up (`WorldScene.WriteObtainedItems`), as the original texts
  286 and 287 do.
- **The original client** reads both forms as the long form, so it reads the short form as character id 0 and
  result 0, which closes its form. It plays effect 345 or 346 for types 1, 2, 3, 4 and 5, and does nothing for types 7
  and 9.

**Gaps**

- An Effectiveness failure is the short form (5, 0). The client shows it as a rejection: no failure effect, and the
  window stays open. The failure notice and the bag sync show the result, and the bag sync clears the scroll and the
  crystal from their slots.
- Gem Extraction with the pliers of a socket that has no gem takes the gold, gives nothing and sends result 1
  (`forge.lua:2534`, `2626-2666`). The server only checks that one socket has a gem. The client stops this case: when
  each slot has an item, Extract is off with the hint "Socket {n} has no gem. Use the pliers of a socket with a gem."
  or, with no free bag slot, "The bag is full. Free 1 bag slot for the gem."
- Equipment Upgrade has no free bag slot check. With a full bag the script removes the equipment and the stone, writes
  the old forge data into the item in bag slot 0 and sends result 1 (`forge.lua:2154-2226`). This is from the code.

---

## Notes

### Socket levels

The forge parameter keeps a level for each socket (see `ItemGemSockets`). The level does not come from the gem:

- Forge (`SetJinglian_Lv`, `forge.lua:540-594`) adds 1 level to the socket that holds the same gem kind, or puts the
  gem kind at level 1 into the first empty socket. A Lv 2 gem in an empty socket gives a Lv 1 socket.
- `Check_StoneLv` (`forge.lua:432-494`) only asks that the gem and the refining gem are at the new socket level or
  higher. Else: "Gem or Refining Gem level does not match".
- Gem Extraction (`getstone_item`, `forge.lua:2577-2700`) gives a gem at the full socket level (`GiveItem` quality
  level + 100) and removes 1 level from the socket. A Lv 2 socket gives a Lv 2 gem and keeps Lv 1. The server log
  `star_tiqu_lg` shows the gem level and the forge parameter before and after.
- The Forge chance (`Forging_Success_Rate`, `forge.lua:268-289`) is 1.0 for the new socket levels 1 to 3. The Combine
  chance (`Combine_Success_Rate`, `forge.lua:66-111`) is 1.0 for Lv 1 attribute gems and for refining gems up to Lv
  3. So a failure needs higher levels.

The change rows of the window follow these rules.

### CMD_CM_ITEM_FORGE_CANACTION (29)

The Blacksmith does not send 29. The craft window sends it at its close ([craft.md](craft.md#unlock-29)). The
server reads `u8` and adds or removes state 101 (`CharacterPrl.cpp:909-915`).
The original client sends it only from the close events of the life skill forms (`UIBreakForm.cpp:369`,
`UIComposeForm.cpp:448`, `UICookingForm.cpp:330`, `UIFoundForm.cpp:436`). The Blacksmith forms remove state 101 with
the ask sure 0. The server adds state 101 in `CPlayer::Open*` and removes it on the ask with sure 0, on each answer and
on each rejection. The client obeys the state restrictions of state 101.

### Equipment Upgrade: undefined global

`can_tichun_item_main` (`forge.lua:2089`) and `tichun_item` (`forge.lua:2174`) read
`GetItemAttr(Equipment, ITEMATTR_MAXURE)`, and `Equipment` is not defined there. `GetItemAttr` gets no item and returns
no value, so the comparison is false and there is no Lua error. Equipment Upgrade works on the server, but a fused
apparel is never matched by its fusion id. The server is not changed.

### Combine failure and item 3075

On a failure, `begin_unite_item` (`forge.lua:149-158`) looks for the Composition Catalyst 3075 to remove, but the
`break` is outside the `if`, so the loop checks only bag slot 0. The first gem (group 1) is removed in all failures.
The server is not changed.

### forgeitem.txt and CMD_CM_FORGE (335)

`forgeitem.txt` and 335 (`CharForge.cpp`) are an old forge system. The original client loads the table but does not
read it, and does not send 335. Its rates and gold do not agree with `forge.lua`. The Blacksmith does not use them.
