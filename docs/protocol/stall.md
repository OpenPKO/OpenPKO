# Stall packets

See [README.md](README.md) for the file path conventions. `CharStall.cpp` is `CStallSystem`
(`sources/Server/GameServer/src/CharStall.cpp`). The original client code is `CBoothMgr` (`UIBoothForm.cpp`), the
readers `SC_Stall*` (`PacketCmd_SC.cpp:2236-2343`) with `NetStall*` (`NetProtocol.cpp:1860-1910`), the head sign
(`UIHeadSay.cpp:366-381`) and the stall model (`Character.cpp:2120-2167`, `:2230-2261`).

## Summary

- A player with the life skill Set Stall (241) clicks it. The client opens the stall setup and sends nothing. The
  setup has 6 slots for each skill level. The seller puts bag items in the slots with a count and a unit price, names
  the stall and sends the setup (330).
- When the server accepts the setup, it adds skill state 99 "Set Stall" to the seller, sends the stall name (859) to
  the players near, locks the bag of the seller and sends the start (858) to the seller only.
- A player near the seller views the stall (331). The server answers with the stall data (854). The buyer buys (332).
  The server moves the gold and the item and sends the sold count (856) to the players near.
- The seller closes the stall (333), or the server closes it at the death of the seller. The server removes state 99,
  unlocks the bag and sends the close (857) to the players near.
- The seller of an open stall can ask for the offline mode (358). The gate then closes the connection with the reason
  -33 (7502), and the seller and the stall stay in the world.
- The client keeps the seller side as `StallSetup` (`src/OpenPKO.Client/Features/Stall`) and the buyer side as
  `StallView`. `StallRequest` walks the buyer near the seller before the view request. `StallSetupWindow` and
  `StallWindow` show them next to the bag. `StallStand` shows the stall model under each seller, and the nameplate
  shows the stall sign over the head.
- The protocol layer uses the legacy names (`src/OpenPKO.Legacy.Protocol/Messages/Stall`). The client messages
  (`src/OpenPKO.Client.Messages/Stall`) use set up, view, buy and close for the commands, and opened, shown, sold, closed
  and name changed for the events.
- `StallRequestTests` and `StallNoticeTests` pin the readers and writers on bytes that the test server sent in one
  stall: a setup with a stack and a weapon, a view, two buys and a close. `CharacterBeginSeeTests` pins a seller
  appear (fixture `stall-seller-begin-see`) with the stall name and state 99.

### Server state

- `StartStall` (`CharStall.cpp:391-403`), in this order: keeps the stall data (`SetStallData`), adds state 99 at the
  level of skill 241 (`StallAction`, `Character.cpp:3270-3277`), sets the stall name and sends 859
  (`SynStallName`, `Character.cpp:6703-6709`), locks the bag, sends the notice "Set stall successful!" and sends
  858 to the seller.
- The server sends a SkillStateSync 511 with state 99 about once a second while the stall is open.
- `CloseStall` (`CharStall.cpp:406-422`) removes state 99, clears the stall name, unlocks the bag, frees the stall
  data, sends the notice "Close stall successful!" and sends 857.
- A sold-out stall stays open. Only the offline stall mode of the server closes an empty stall
  (`CharStall.cpp:907-926`).
- Logout and disconnect free the stall data with no packet (`Player.cpp:128-132`).
- `GetStallNum` gives the slot count: the level of skill 241 × 6, or 0 with no skill or with no skill control
  (`Character.cpp:7106-7119`).

---

## Stall setup (330)

**Type**

- C→S to the game server, opcode 330 (`CMD_CM_STALL_ALLDATA`). Writer: `StallAllDataRequest`
  (`Messages/Stall/StallAllDataRequest.cs`) with `StallGoods` through `SetUpStallEncoder` for `SetUpStallCommand`.

**Payload**

- `string` stall name, `u8` goods count n, then n × (`u8` grid, `u32` unit price, `u8` count, `u8` bag slot)
  (`PacketCmd_CS.cpp:706-720`, `RoleCommon.h:284-298`).

**Server**

- `CStallSystem::StartStall` (`CharStall.cpp:47-404`). Each refusal is a system notice and no packet. The checks
  come in this order:
  - the seller: dead (no notice), at sea ("Unable to vend while in boat!"), in a trade, other trade action, ship
    build, locked bag or no item control, bag password lock, book read;
  - the stall: slot count 0 or more than 24, no name, no free stall data;
  - the place: no map, a map that does not permit a stall ("Unable to vend in this map!"), an NPC within 150 cm
    ("Stay away or get shot by the NPC!"), another stall within 150 cm ("You are stalling too close to other
    player's stall!");
  - the goods: goods count 0 or more than the slot count, a grid not lower than the slot count, unit price × count
    more than 1,000,000,000, an empty bag slot, no item record, a bound item ("Item %s is bind, cannot be sold!"), an
    item that is not tradable, fewer units in the bag than the count, the same grid or bag slot two times, a ship
    deed with no ship.
- A count of 0 becomes 1 (`CharStall.cpp:333-336`). The server cuts the name to 63 characters
  (`Character.cpp:6629-6635`).
- A unit price above 2,000,000,000 is a barter price that holds an item id and a count (`CharStall.cpp:248-262`). The
  client sends no barter price.
- On success, see Server state.

**Client**

- A click on skill 241 in the hotbar or the skill window (`PlayerAttack.UseSkill` → `OpenForm`) runs the cast check of
  the arm press and the job maximum, as for each skill. Then it calls `PlayerAttack.StallSetupAction`, which
  `WorldScene.OpenStallSetup` sets. A level above the job maximum stops the click with an error log and no message,
  as the original client does (`STAttack.cpp:491-503`).
- `StallSetup.Show(level)` makes `level × 6` slots. `HudScreen.OpenStallSetup` closes the buyer window, the NPC shop,
  the sea trade and the black market, opens the bag and places `StallSetupWindow` at the left of the bag. The window
  shows the seller name, the stall name box (32 characters at most) and the slots, with the unit price under each item.
- A drag of a bag item onto a slot (`StallSetupWindow.CanDropOn`, `StallSetup.CanPut`): the slot takes the item when the
  setup is not open, the bag item is valid (`BagItem.IsValid`), the item table says it can be traded
  (`ItemEntry.CanTrade`) and no other slot holds the same bag slot. Else the slot shows the `forbid` cursor and gives
  no message, as the original client does (`UIBoothForm.cpp:743`, `:762-763`).
- A drop opens `StallPricePopup` ("Sell price"): the count field for a stack of 2 or more, at most the stack, and
  the unit price field, with the total. Confirm checks the values (`StallSetup.CheckItem`) and shows a failure in
  `MessagePopup` over the popup: "Quantity cannot be lower than 1" (449), "Price cannot be lower than 1" (451), "Total
  amount cannot exceed 1 Billion" (452, total 1,000,000,000 or more). The design text of 451 replaces the original
  "Price cannot be lower than 0", because the original refuses 0. A valid put closes the popup and fills the slot
  (`StallSetup.Put`). A drop on a full slot replaces the old item. The bag item becomes faded
  (`InventoryWindow.SetUsedBagSlots`).
- A drag of a filled slot to the bag, before the stall opens, empties the slot (`StallSetup.Take`), as the original
  does (`PopFromBoothSetup`, `UIBoothForm.cpp:973-990`).
- A bag change before the stall opens removes each stall setup item whose bag slot no longer holds the item with
  enough units (`StallSetup.RemoveChangedItems`).
- Set stall is on when the name box has a text that is not only spaces and a slot has an item, as the design says. Set
  stall and Enter in the name box send the name to `WorldScene.SetUpStall` and `StallSetup.SetUp`. A name that is empty
  or only spaces gives "Please enter Stall title" (447), which only Enter can show. A name that contains a text of the
  name filter gives "Illegal Stall name. Please input again" (448). Both show in `MessagePopup`. The name filter is the
  name table of `scripts/lua/filter.clu` (`NameFilterTable`, `tables/name-filter.json`), as the original
  `CTextFilter::NAME_TABLE` (`UIBoothForm.cpp:510-513`). With no item the client sends nothing. Else it stops the walk
  and the attack of the character and sends `SetUpStallCommand` with each filled slot in slot order.
- The server refusals come as system messages and show in the System channel of the chat panel.

**Gaps**

- None.

---

## Stall start (858)

**Type**

- S→C from the game server, opcode 858 (`CMD_MC_STALL_START`). Reader: `StallStartNotice`
  (`Messages/Stall/StallStartNotice.cs`) through `StallDecoder.DecodeStart` → `StallOpenedEvent(SellerId)`.

**Payload**

- `u32` world id of the seller.

**Server**

- `StartStall` sends it to the seller only, after the success notice (`CharStall.cpp:398-402`).

**Client**

- `WorldScene.OpenStall`, for the own world id: `StallSetup.Open` and `HudScreen.RefreshStallSetup`. The window gets the
  note "Open", hides Set stall, shows Close stall, makes the name box read-only and locks the slots, as the original
  does (`UIBoothForm.cpp:424-436`). No item goes in or out after this.

**Gaps**

- None.

---

## Offline mode (358)

**Type**

- C→S, opcode 358 (`CMD_CM_OFFLINE_MODE`). The gate handles it and does not send it on to the game server. Writer:
  `OfflineModeRequest` (`Messages/Stall/OfflineModeRequest.cs`) through `StartOfflineModeEncoder` from
  `StartOfflineModeCommand`.

**Payload**

- Empty. `CS_OfflineMode` (`PacketCmd_CS.cpp:70-77`).

**Server**

- The gate (`GateServer/src/ToClient.cpp:532-605`) handles 358 only for a player in the `Playing` state. It asks the
  game server with `CMD_TM_OFFLINE_MODE` and waits for a result code (`NetRetCode.h:121-128`).
- `GameServerApp::TM_OFFLINE_MODE` (`GameServerApp.cpp:356-430`) gives:
  - `Disabled` when the config does not set `stall_offline` (or `offline_stall`) to 1 (`Config.cpp:307-309`,
    `:395-397`).
  - `Dead` for a dead character, and `Refuse` on a map that does not save the position or on a boat.
  - `Success` in all other cases. It does not look for an open stall. It sets the offline time to `stall_interval`
    hours (default 48, `Config.cpp:78`, `:331-333`) and stops the trade and party requests to the character.
- On `Success` the gate sends the disconnect 7502 with the reason -33 and closes the connection
  ([session.md](session.md#gatedisconnect-7502-server-to-client)). The character stays on the game server.
- On `Disabled` the gate sends the system message "Offline mode is disabled in this map." On the other codes it sends
  "Something went wrong trying to use offline mode." No disconnect comes.
- While the character is offline, its script timers stop (`CharacterRun.cpp:121`). At the end of the offline time the
  server removes it (`CharacterRun.cpp:109-116`). With `stall_empty_dc = 1`, the sale of the last item of the stall
  also removes it (`CharStall.cpp:907-926`).
- The test server has `stall_offline = 1`, `stall_empty_dc = 1` and `stall_interval = 48`.
- A new login to the account ends the offline mode. On the test server the first login gets no login reply and the
  connection closes, because the group server removes the offline character. The next login enters the world with no
  stall.

**Client**

- The original client sends 358 from the Offline Mode button of the system menu and its confirm form
  (`system.clu:75`, `:428-440`, `UISystemForm.cpp:854-858`, `:989-996`), with or without a stall. Then it clears its
  stall form (`UIBoothForm.cpp:438-451`).
- Our stall setup window has the button Offline mode next to Close stall. It shows only while the stall is open,
  from the start (858) of the own stall to its close.
- The button opens a confirm popup. It tells that the character and the stall stay in the world, that the connection
  closes and the game goes back to the main menu, and that the player can then close the client.
- At "Go offline", `WorldScene.StartStallOfflineMode` gets `StartOfflineModeCommand` from
  `StallSetup.StartOfflineMode`, which gives it only for an open stall, and sends it. `StallOfflinePopup` then shows
  "The server is starting offline mode." with a moving progress line, and it cannot be closed.
- At the reason -33 (7502), the popup shows that the connection closes in a few seconds, and the line fills in 4 s.
  The gate closes the connection 4 s after the packet (`TC_DISCONNECT`, `remain = 4000`, `GateServer.h:56`). Then the
  main menu shows the offline mode text.
- With no 7502 in 5 s (a refusal, or no answer from the game server), the popup shows "The server did not start
  offline mode. Your stall stays open." with OK. The gate sends the cause of a refusal as a system message.

**Gaps**

- The client sends 358 only with an open stall. It has no offline mode without a stall.
- The refusal messages come as system messages of the gate, and the stall stays open with the connection.

---

## Stall name (859) and the stall name of the appear packet

**Type**

- S→C from the game server, opcode 859 (`CMD_MC_STALL_NAME`). Reader: `StallNameNotice`
  (`Messages/Stall/StallNameNotice.cs`) through `StallDecoder.DecodeName` →
  `StallNameChangedEvent(CharacterId, Name)`.
- The appear packet carries the stall name after the guild permission (`ActorCreate.StallName`,
  `CharacterPacket.cpp:62`). `CharacterStateMapper` maps it to `CharacterState.StallName`. See
  [view.md](view.md#characterbeginsee-504).

**Payload**

- `u32` world id of the seller, `string` stall name.

**Server**

- `SynStallName` (`Character.cpp:6703-6709`) to the players near, from `StartStall` only. The close clears the name
  with no packet. An appear after the close carries an empty name.

**Client**

- `Character.ChangeStallName` sets the name in the character state, and the nameplate shows it on the stall sign.
- The stall sign shows over the nameplate of each character with state 99 (`Nameplate.UpdateStallSign`,
  `StallStand.FindLevel`). At level 3 the name has the accent color (`StallSignStyle.HighestLevelName`), as the
  original has its second sign at level 3 (`_RenderShop2`). The sign is a part of the nameplate. The name of a
  seller always shows under its sign, as the design shows.
- While the mouse is on a sign, the world hover picks no character and shows the `active` cursor, and the sign gets
  its hover border. The sign is over the head, so with the camera above, a pick under the sign finds the body of the
  seller.
- A hover, an attack or a target mark on a seller does not add the HP bar or the state icons to its nameplate
  (`Nameplate.ShouldShowHp`, `Nameplate.UpdateStateIcons`). Thus the nameplate keeps its size and the sign stays
  under the mouse. The original shows the HP bar of a hovered seller (`CHeadSay::Render`, `_IsShowLife`). The keys
  that show all names, and the rules for the own character and the team mates, stay the same.
- The `stall_signs` input action (default key S) hides the signs and the stall models of all sellers and shows them
  again (`WorldScene.ToggleStallSigns`, `CharacterRegistry.ChangeStallsShown`), with the system message "Stall signs
  are hidden" or "Stall signs are shown". The original key S does the same with "Hide player stall: On" and "Off"
  (`WorldScene.cpp:1330-1343`) and shows `hidestall.tga` in place of the sign, which is not in the client files.

**Gaps**

- None.

---

## Stall close (333) and stall close notice (857)

**Type**

- C→S 333 (`CMD_CM_STALL_CLOSE`). Writer: `StallCloseRequest` through `CloseStallEncoder` for `CloseStallCommand`.
- S→C 857 (`CMD_MC_STALL_CLOSE`). Reader: `StallCloseNotice` through `StallDecoder.DecodeClose` →
  `StallClosedEvent(SellerId)`.

**Payload**

- 333: no body (`PacketCmd_CS.cpp:741-746`).
- 857: `u32` world id of the seller.

**Server**

- `CloseStall` (`CharStall.cpp:406-422`) from the 333 handler (`CharacterPrl.cpp:640-643`) and from the death of the
  seller (`Character.cpp:1760`). A player with no stall gets nothing. It sends the notice "Close stall successful!",
  a SkillStateSync with no state 99, then 857 to the players near.

**Client**

- Close stall and the close button of the window (`WorldScene.CloseStall`, `StallSetup.Close`): when the stall is
  open, the client plays the wait pose (`StallStand.StandUp`) and sends 333, as the original does
  (`UIBoothForm.cpp:544-561`). The window closes at once. Before the stall opens, the close only hides the window and
  frees the bag items.
- Esc closes the setup only before the stall opens, as the original `CBoothMgr::CloseForm` (`UIBoothForm.cpp:132-143`).
- 857 for the own world id hides the setup (`WorldScene.CloseStallByServer`). 857 for the seller of the open buyer
  window closes that window and shows the screen text "<seller> closed the stall".
- A map change closes both windows with no packet (`WorldScene.LeaveStall`).

**Gaps**

- The original client closes its one stall form at each 857, also for another seller near (`NetStallClose`,
  `NetProtocol.cpp:1901-1904`). The close of the form sends 333 when the own stall is open, so a stall near that
  closes also closes the own stall. Our client acts only on the world id of the own stall or of the viewed stall.

---

## Stall view (331) and stall data (854)

**Type**

- C→S 331 (`CMD_CM_STALL_OPEN`). Writer: `StallOpenRequest` through `ViewStallEncoder` for `ViewStallCommand`.
- S→C 854 (`CMD_MC_STALL_ALLDATA`). Reader: `StallAllDataNotice` with `StallGoodsData` through
  `StallDecoder.DecodeAllData` → `StallShownEvent(SellerId, Name, Items)`.

**Payload**

- 331: `u32` world id of the seller (`PacketCmd_CS.cpp:722-728`).
- 854 (`CharStall.cpp:939-1040`, read at `PacketCmd_SC.cpp:2236-2316`): `u32` world id of the seller, `u8` goods
  count n, `string` stall name, then n × goods:
  - `u8` grid, `u16` item id, `u8` count, `u32` unit price, `u16` item type;
  - item type 43 (ship deed): `u8` 1 with the boat data of the trade (see
    [player-trade.md](player-trade.md#trade-item-811814)), or `u8` 0 with no data;
  - else the trade item content: 4 × `u16` endure and energy, `u8` forge level, `u8` valid, `u8` tradable, `u32`
    expiration, `u32` forge value, `u32` instance id, `u8` has attributes and 5 × (`u16`, `u16`) attributes
    (`ItemGrid.ReadTradeContent`).

**Server**

- `CStallSystem::OpenStall` (`CharStall.cpp:424-463`) from the 331 handler (`CharacterPrl.cpp:630-633`). Refusals
  with a system notice: a ship build, a trade, at sea, a seller with no stall ("Character《<name>》not in Set Stall
  condition!"). A seller that is not found gets nothing. The server has no distance check.
- `SyncData` sends 854 to the buyer only. It stops with a notice to both players and sends nothing when an item record
  or an item grid is missing (`CharStall.cpp:960-972`, `:1011-1016`).

**Client**

- A click on a stall sign (`PlayerController` asks `NameplateLayer.FindStallSign` before the character pick, as the
  original `WorldScene.cpp:465-495`) or the player menu entry "View Stall" (`PlayerMenu.ViewStallButton`, shown for
  another player with state 99 when the own character has none) calls `WorldScene.RequestStallView`. It refuses with no
  message when the own character has a stall or the target has none (`MouseDown.cpp:822`). Then `StallRequest`:
  - a seller within 3 m: the client faces it and sends 331 at once;
  - else the character walks to 2.5 m from the seller on its own side and sends 331 when the walk ends within 5 m.
    A walk that ends further, a seller that leaves the view and each other click or walk request cancel it. The
    original walks to 2.5 m in front of the seller and refuses at the end when the seller is further than 5 m
    (`MouseDown.cpp:822-842`, `STNpcTalk.cpp:61-73`).
- 854 (`WorldScene.ShowStall`): `StallView.Open` keeps the items by grid in 18 slots, and `HudScreen.OpenStallView`
  closes the setup and places `StallWindow` at the left of the bag. The title is the stall name, under it the seller
  name, then 18 slots with the unit price under each item and the item tooltip. The original buyer form also has 18
  slots (`UIBoothForm.cpp:227`).
- The item data maps to `BagItem` (`BagSyncMapper.ToBagItem`), as for the trade.

**Gaps**

- A ship deed carries no boat data to the client: the bridge drops it, as for the trade, and the tooltip shows the
  deed item only.
- A ship deed with no boat data shows as the deed. The original client does not add it to the form.
- The unit price is the raw value of the stall data. A barter price of another client (above 2,000,000,000, with the
  wanted item id and count in it, `CharStall.cpp:248-262`) shows as a gold price, and a buy of it sends the bag slot
  of the drop, not the wanted item.

---

## Stall buy (332) and delete goods (856)

**Type**

- C→S 332 (`CMD_CM_STALL_BUY`). Writer: `StallBuyRequest` through `BuyStallItemEncoder` for `BuyStallItemCommand`.
- S→C 856 (`CMD_MC_STALL_DELGOODS`). Reader: `StallDeleteGoodsNotice` through `StallDecoder.DecodeDeleteGoods` →
  `StallItemSoldEvent(SellerId, Slot, Count)`.

**Payload**

- 332: `u32` world id of the seller, `u8` grid, `u8` count, `u8` target bag slot (`PacketCmd_CS.cpp:730-739`).
- 856: `u32` world id of the seller, `u8` grid, `u8` sold count.

**Server**

- `CStallSystem::BuyGoods` (`CharStall.cpp:505-905`). Refusals with a system notice: bag password lock, book read,
  ship build, trade, at sea, full bag, grid not found ("Item has been sold to someone else!"), unit
  price × count more than 1,000,000,000, not enough gold, an item that is missing or changed in the bag of the seller,
  the ship limit, a bag that cannot take the item. A seller that is not found or has no stall, and a count of 0, get
  nothing. A count above the stall count becomes the stall count.
- For a gold price the server puts the item in the first free bag slot of the buyer and does not read the target bag
  slot. Only the barter path reads it (`CharStall.cpp:600`).
- On success: the gold moves, the seller gets a notice with the buyer, the count and the total, the attributes and the
  bag of the seller sync, 856 goes to the players near (`DelGoods`, `CharStall.cpp:929-937`, sent at `:865`), the
  buyer gets a notice and a bag sync. A slot with count 0 leaves the stall data.
- The barter path sends one 856 with count 1 for each unit it exchanges (`CharStall.cpp:656`).

**Client**

- A drag of a stall item to a bag slot (`DragSource.Stall`, `InventoryWindow.StallItemDropped`), or a right click on a
  stall item with the first free bag slot, opens `StallBuyPopup` ("Buy"): the count field for a stack, at most the
  stall count, and the question "Spend <total> to buy <count> x <item>?". Buy (`StallView.Buy`) gives "Quantity
  cannot be lower than 1" (449) for a count of 0, and "Item has already been bought by another player" (453) when the
  slot is empty, in `MessagePopup`. Else it sends 332 with the slot, the count and the bag slot.
- 856 (`WorldScene.SellStallItem`): for the own world id, `StallSetup.Sell` lowers the count of the slot or empties
  it. For the seller of the open buyer window, `StallView.Sell` does the same, as the original
  (`NetProtocol.cpp:1893-1899`). A buy popup stays open when its slot becomes empty, and its Buy then gives 453 and
  closes it, as the original (`UIBoothForm.cpp:690-715`).

**Gaps**

- The server notices of the sale come as system messages and show in the System channel of the chat panel.

---

## Set Stall state 99 on the client

- `StallStand` (a child of each character) follows the skill states. With state 99 it loads `baitan1.glb`,
  `baitan2.glb` or `baitan3.glb` for level 1, 2 and 3 (`models/item`, converted from `model/item/baitan*.lgo` as
  system models, `ItemConverter.StallModels`), and at level 3 it plays pose 30 (`POSE_SEAT2`) in a loop. When the
  state goes, it removes the model and a seated seller plays the wait pose. The original reads the level of the last
  stall state of any character (`CChaStateMgr::GetLastShopLevel`). Our client reads the level of the seller.
- The removal of state 99 from the seller of the open buyer window, and the disappear of that seller, close the window
  (`Character.cpp:2164-2167`, `NetProtocol.cpp:675`).
- The table restrictions of state 99 (`skilleff.txt:96`) stop the walk, the attack, the skills and the item use of
  the main character (`StateRestrictions`), and NPC talk (`StateRestrictions.CanTalkToNpcs`). While the main character
  has state 99, the client also ignores the Rest key (`STPose.cpp:68-69`), refuses the view of another stall, hides
  Party fight in the player menu for both sides (`UIStartForm.cpp:1622-1623`), and refuses a change of character with
  the screen text "Please close your stall before switching characters." (`UISystemForm.cpp:1304-1306`).

## Not ported

- Stall search 87 and its result 588, the barter price. 855 `CMD_MC_STALL_UPDATE` has no sender.
