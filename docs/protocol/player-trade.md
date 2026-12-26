# Player trade packets

See [README.md](README.md) for the file path conventions. `CharTrade.cpp` is `CTradeSystem`
(`sources/Server/GameServer/src/CharTrade.cpp`). The original client code is `CTradeMgr` (`UITradeForm.cpp`) and the
player menu `CStartMgr::PopMenu` and `_evtPopMenu` (`UIStartForm.cpp`).

## Summary

- A player asks a player near for a trade (312). The server sends the request (811 with sub-command 812) to the
  target only. The target accepts (313), and the server sends the trade page (811/815) to both players. Each player
  can cancel (315), and the server sends the cancel (811/813) to both.
- In the trade, each player puts items in (316) and sets gold (319). The server sends each change (811/814 and
  811/819) to both players. Each player locks the own side (317): the server sends the lock (811/816) to the other
  player only. When both sides are locked, each player confirms (318): the server sends the confirm (811/817) to the
  other player only. When both players confirm, the server makes the trade and sends the result (811/818) to both.
- The legacy protocol calls it the character trade (`CHARTRADE`). The protocol layer keeps that name
  (`src/OpenPKO.Legacy.Protocol/Messages/CharacterTrade`). The client messages (`src/OpenPKO.Client.Messages/Trade`), the
  bridge (`src/OpenPKO.Client.LegacyBridge/Trade`) and the client (`src/OpenPKO.Client/Features/Trade`) use "trade".
- Each packet has the trade type: 0 `TRADE_CHAR` (two characters on land) or 1 `TRADE_BOAT` (two ships, the cargo
  trade). The client maps them to `TradeKind.Character` and `TradeKind.Ship` (`TradeKindMapper`). The client asks
  only for the character trade. The server refuses each request at sea, so the ship trade does not start on this
  build.
- The client keeps the open trade as `TradeSession`: the kind, the requester, the acceptor and the two trade sides
  (`TradeSide`). A side has 18 slots, the gold, the lock and the confirm. `TradeWindow` shows the session next to the
  bag. The other player is at the top, the own side is at the bottom.
- The 811 decoder (`TradeDecoder`) reads the sub-command first (`PacketReader.PeekUShort`) and then the reader of
  that sub-command. Each reader checks its own sub-command.
- `CharacterTradeNoticeTests` pins the readers of 812, 813 and 815 on bytes that the test server sent: one player
  asks, the other accepts, the first cancels. The world ids in the packets are the ids of the two characters.
- `CharacterTradeWindowNoticeTests` pins the readers of 814 (a stack, a weapon with instance attributes, a ship deed
  with its boat data, an item back to the bag), 816, 817, 818 and 819 on bytes that the test server sent in a full
  trade with items and gold.
- A check on the test server with two connections confirmed:
  - 312 reaches only the target as 812, with the id of the requester. The requester gets no packet.
  - 815 reaches both players with the same body: the acceptor id first, then the requester id.
  - 315 from either player gives 813 to both players, with the id of the player who sent 315.
  - A request of a character below level 6 gets the notice "Level too low,unable to trade!" and no 812.
  - An accept (313) with the id of a player near starts a trade also when that player sent no request, also a player
    below level 6 (see Gaps of 313).
  - End play of one player gives 813 to the other player only, with the id of the player who left.
  - 814 and 819 reach both players. 816 and 817 reach only the other player: the player who locks or confirms gets no
    packet.
  - An item that is not tradable gets the notice "Item [<name>] unable to trade!" and no 814. A bag slot that has no
    item gets "Unknown item index message!".
  - An item change after the own lock gets "Character item trade button confirmed, unable to input any more item!".
    A gold change gets "Character item trade button confirmed, unable to make anymore changes!".
  - At the success, the gold notices ("You obtained <gold> from <name> the gold!"), the attribute syncs and the bag
    syncs come before 818.

### Server state

- `CTradeSystem::Accept` (`CharTrade.cpp:242-483`) makes the trade data, sets it on both main characters, adds state
  85 (`SSTATE_TRADE`, `TradeAction`, `Character.h:253`) to both and locks both bags (`CKitbag::Lock`). The state 85
  comes to the client as a skill state change.
- A request makes no server state: the server keeps no list of the requests. 313 needs no request before it.
- `Cancel` (`CharTrade.cpp:485-574`) and `Clear` (`CharTrade.cpp:576-645`) unlock both bags, reset the item states,
  remove the trade data and remove state 85.
- An item in the trade disables its bag slot (`CKitbag::Disable`). The lock (317) sets `bReqTrade` or `bAcpTrade`, and
  the confirm (318) sets `bReqOk` or `bAcpOk` of the side. A locked side refuses all item and gold changes.

---

## Character trade request (312)

**Type**

- C→S to the game server, opcode 312 (`CMD_CM_CHARTRADE_REQUEST`). Writer: `CharacterTradeRequest`
  (`Messages/CharacterTrade/CharacterTradeRequest.cs`) through `RequestTradeEncoder` for `RequestTradeCommand`.

**Payload**

- `u8` trade type, `u32` world id of the target (`CharacterPrl.cpp:467-472`).

**Server**

- `CTradeSystem::Request` (`CharTrade.cpp:48-230`). Each refusal is a system notice to the requester and no packet:
  - the requester: the item mall is open ("Unable to trade!"), a ship build ("Boat building in progress, unable to
    trade!"), a stall, a book read, a locked bag or an item action that is not permitted, a bag password lock;
  - the target is not found near the requester or is not a player ("Invited player has left the game!"), the target
    uses the bank, the item mall is open for the target;
  - the requester main character is below level 6 ("Level too low,unable to trade!");
  - the target builds a ship, has a stall, reads a book, has a locked bag or a bag password lock (each notice names
    the target);
  - for type 1, a side that is not a ship ("Trading character type not match!", also to the target);
  - one side is at sea ("Trade request is restricted in sailing mode!"), the requester has a forge cost pending ("You
    cannot accept another trade at the moment!");
  - the target trades ("<name> is trading in progress!"). A requester that trades gets no notice.
- When all checks pass, the server sends 812 to the target (`CharTrade.cpp:222-228`).
- The server finds the target only within 10 m of the requester: `SubMap::FindCharacter` searches a circle of 1000 cm
  around the requester (`SubMap.cpp:959-972`). A target that is further away gives "Invited player has left the
  game!", also when the target is in sight.

**Client**

- The "Trade" entry of the player menu (`PlayerMenu.TradeButton`). It shows only for another player in the world
  (`PlayerMenu.Open`), when `TradeRequest.FindBlock` gives `None`: the main character and the target are both on land,
  the main character is level 6 or more, and the map is not `starena1`, `starena2` or `starena3`. The party map flag
  (`CanParty` of the map entry) does not hide it. The member menu of the party frame and the name menu of the chat do
  not show it: they have no world id.
- A press runs the check again (`WorldScene.RequestTrade`): a side on a ship writes "To trade, both party must in
  character or ship status", a level below 6 writes "Characters below Lv 6 are not allowed to request for trade", as
  the original client does. Else it sends `RequestTradeCommand(Character, world id)` (`TradeRequest`):
  - at once, when the target is within 8 m. The 2 m below the server range allow for the time the server takes to
    see the last steps of both players;
  - else the main character walks to 6 m from the target, on its own side, and the request goes when the target is
    within 8 m. A ground click, an NPC or scene event click, a death or a map change cancels the walk. The walk ends
    with no request when the main character stops further than 8 m, or the target leaves the sight.
- No player menu opens while a trade is open.
- **The original client** shows the whole player menu only when the map flag permits a party, and no menu on a
  starena map (`UIStartForm.cpp:1510`, `1547`). The "Trade" entry is on for two characters on land or two ships
  (`UIStartForm.cpp:1568-1579`). The level 6 check is in the press (`UIStartForm.cpp:1322-1344`). It sends 312 with
  no distance check, so a target further than 10 m gets the server notice. A separate entry
  "Cargo Trade" sends type 1 for two ships (`UIStartForm.cpp:1395-1407`).

**Gaps**

- The server notices of a refusal come as system messages (517) and show in the System channel of the chat panel.
  The client changes nothing else.

---

## Character trade accept (313)

**Type**

- C→S to the game server, opcode 313 (`CMD_CM_CHARTRADE_ACCEPT`). Writer: `CharacterTradeAccept`
  (`Messages/CharacterTrade/CharacterTradeAccept.cs`) through `AcceptTradeEncoder` for `AcceptTradeCommand`.

**Payload**

- `u8` trade type, `u32` world id of the requester (`CharacterPrl.cpp:474-479`).

**Server**

- `CTradeSystem::Accept` (`CharTrade.cpp:242-483`). Each refusal is a system notice and no packet: a ship build, a
  stall, a book read, a locked bag, a bag password lock or a death of either side, an accept of the own id ("Unable to
  self trade!"), a requester that is not found ("Notified character has left!"), the bank or the item mall of either
  side, a type that does not match, one side at sea, a forge cost pending, and a trade of either side.
- When all checks pass, the server starts the trade (see Server state) and sends 815 to both players.

**Client**

- The "Accept" button of the trade card (`InviteCard`, see 812). `TradeSession.Accept` removes the card and gives
  `AcceptTradeCommand(Character, requester id)`.
- "Decline" removes the card and sends nothing.
- **The original client** sends 313 from the Yes button of the request box and nothing from No
  (`UITradeForm.cpp:143-151`).

**Gaps**

- The server does not check for a request: 313 with the world id of any player near starts a trade. It also skips
  the level 6 check, which only `Request` makes. A modified client can open a trade with a player who asked for none.
  The target sees the trade start with no question.
- 314 (`CMD_CM_CHARTRADE_REJECT`) has an empty handler (`CharacterPrl.cpp:481-483`). Neither the original client nor
  the client sends it.

---

## Character trade cancel (315)

**Type**

- C→S to the game server, opcode 315 (`CMD_CM_CHARTRADE_CANCEL`). Writer: `CharacterTradeCancel`
  (`Messages/CharacterTrade/CharacterTradeCancel.cs`) through `CancelTradeEncoder` for `CancelTradeCommand`.

**Payload**

- `u8` trade type, `u32` world id of the other player of the trade (`CharacterPrl.cpp:485-490`).

**Server**

- `CTradeSystem::Cancel` (`CharTrade.cpp:485-574`). It ends the trade and sends 813 to both players. With no trade,
  it writes only the log `trade_error`. An id that is the own id, or that is not the requester or the acceptor, gets
  a notice and ends nothing.

**Client**

- The Cancel button and the close button of the trade window (`TradeWindow.CancelRequested`), and Esc
  (`WorldScene.StepBack`) while a trade is open, after the game menu and the fight invite. `TradeSession.Cancel`
  gives `CancelTradeCommand(kind, id)` with the requester id when the main character accepted, else the acceptor id,
  as the original client does (`UITradeForm.cpp:153-166`). It gives the command one time only for each trade
  (`TradeSession.CanCancel`). While the trade is open, Esc closes no other window and does not open the game menu: a
  second Esc sends nothing. After the cancel, the window sends no item, gold, lock or confirm. The trade stays open
  until 813 comes.
- **The original client** sends 315 from the close and No buttons of the trade window, and from `CloseAllForm`
  (`UITradeForm.cpp:649-656`, always with the requester id).

**Gaps**

- None.

---

## Character trade item (316)

**Type**

- C→S to the game server, opcode 316 (`CMD_CM_CHARTRADE_ITEM`). Writer: `CharacterTradeItem`
  (`Messages/CharacterTrade/CharacterTradeItem.cs`) through `PutTradeItemEncoder` for `PutTradeItemCommand` and
  `TakeTradeItemEncoder` for `TakeTradeItemCommand`.

**Payload**

- `u8` trade type, `u32` world id of the other player, `u8` operation, `u8` trade slot, `u8` bag slot, `u8` count
  (`CharacterPrl.cpp:492-501`). The operation is 4 (`TRADE_DRAGTO_TRADE`, an item into the trade) or 3
  (`TRADE_DRAGTO_ITEM`, an item back to the bag), `CharacterTradeOperation`.

**Server**

- `CTradeSystem::AddItem` (`CharTrade.cpp:817-1192`). Each refusal is a system notice to the player and no packet:
  - the id is the own id or not the other player of the trade, the own side is locked ("Character item trade button
    confirmed, unable to input any more item!"), a trade slot of 18 or more, a bag slot outside the bag ("Unknown item
    index message!");
  - into the trade: the bag slot has no item or is in the trade already, the trade slot has an item, the item table
    or the item says that it is not tradable ("Item [<name>] unable to trade!"), the item is locked ("Item is bind,
    cannot be traded!");
  - into the trade, a ship deed (item type 43): the ship is at sea, the other player has the most ships, the ship
    data has an error or cannot be saved;
  - back to the bag: the trade slot has no item.
- A count of 0 is 1. The count is 99 at most (`ROLE_MAXNUM_ITEMTRADE`) and the stack at most.
- The server sends 814 to both players. A take ignores the bag slot of the packet: the item goes back to the bag slot
  that it came from.

**Client**

- A drop of a bag item on an own slot of the trade window (`TradeWindow.DropOn`). The slot takes the drop only when
  `TradeSession.CanPut` permits it: the own side is not locked, the trade slot is empty and the bag item is not in the
  trade.
  - A stack of more than 1 opens the quantity popup first, with the stack count as the maximum.
  - A ship deed (item type 43) opens a message box with the warning "Trading of Vessel Deed will result in a
    decrease of ship level and EXP" and asks for the item at the same time.
  - `TradeSession.Put` gives `PutTradeItemCommand(kind, other id, trade slot, bag slot, count)`. The encoder writes a
    count of 255 at most.
- A take: a drag of an own item to a bag cell (`InventoryWindow.TradeItemDropped`). `TradeSession.Take` gives
  `TakeTradeItemCommand(kind, other id, trade slot, bag slot)` with the bag slot of the item, and a count of 0. A drop
  at another point takes nothing, as in the original client.
- **The original client** sends the put from `LocalSaleItem` and the number box (`UITradeForm.cpp:451-501`), and the
  take from `LocalCancelItem` with the bag slot of the drop (`UITradeForm.cpp:503-510`).

**Gaps**

- None for the character trade. The cargo trade of two ships (type 1) is not in the client.

---

## Character trade lock (317)

**Type**

- C→S to the game server, opcode 317 (`CMD_CM_CHARTRADE_VALIDATEDATA`). Writer: `CharacterTradeValidateData`
  (`Messages/CharacterTrade/CharacterTradeValidateData.cs`) through `LockTradeEncoder` for `LockTradeCommand`.

**Payload**

- `u8` trade type, `u32` world id of the other player (`CharacterPrl.cpp:521-526`).

**Server**

- `CTradeSystem::ValidateItemData` (`CharTrade.cpp:1194-1279`). It refuses a dead player ("Dead pirates are unable to
  trade.", to both) and a wrong id. Else it locks the side and sends 816 to the other player only.

**Client**

- The Lock button of the trade window. `TradeSession.Lock` gives `LockTradeCommand(kind, other id)` one time and
  locks the own side at once, because the server sends no 816 to the player who locks. Lock, Set and the own slots
  are then off.
- **The original client** sends it from `btnYes` and turns off the yes and gold buttons at once
  (`UITradeForm.cpp:168-180`).

**Gaps**

- When the server refuses the lock, the own side stays locked in the client, as in the original client. Only Cancel
  is then on.

---

## Character trade confirm (318)

**Type**

- C→S to the game server, opcode 318 (`CMD_CM_CHARTRADE_VALIDATE`). Writer: `CharacterTradeValidate`
  (`Messages/CharacterTrade/CharacterTradeValidate.cs`) through `ConfirmTradeEncoder` for `ConfirmTradeCommand`.

**Payload**

- `u8` trade type, `u32` world id of the other player (`CharacterPrl.cpp:528-533`).

**Server**

- `CTradeSystem::ValidateTrade` (`CharTrade.cpp:1281-2157`). With a side that is not locked, it does nothing. Else it
  marks the confirm of the side and:
  - when the other side has not confirmed, sends 817 to the other player only (`CharTrade.cpp:2140-2154`);
  - when both sides have confirmed, checks the gold and the IMP of both sides (a notice and no packet), checks the
    free bag slots of both (`HasLeaveBagGrid`, `CharTrade.cpp:1441-1476`, see 818), moves the items, the gold and the
    IMP, and saves both characters. Then it sends the gold notices, the attribute syncs
    (`SynAttr(enumATTRSYN_TRADE)`), the bag syncs (`SynKitbagNew(enumSYN_KITBAG_TRADE)`), 611 when IMP moved, and 818
    to both.

**Client**

- The Confirm button of the trade window. It is on only when both sides are locked and the own side has not
  confirmed (`TradeSession.CanConfirm`). `TradeSession.Confirm` gives `ConfirmTradeCommand(kind, other id)` one time
  and marks the own side as confirmed.
- **The original client** sends it from `btnTrade` (`UITradeForm.cpp:182-189`).

**Gaps**

- None.

---

## Character trade money (319)

**Type**

- C→S to the game server, opcode 319 (`CMD_CM_CHARTRADE_MONEY`). Writer: `CharacterTradeMoney`
  (`Messages/CharacterTrade/CharacterTradeMoney.cs`) through `SetTradeGoldEncoder` for `SetTradeGoldCommand`.

**Payload**

- `u8` trade type, `u32` world id of the other player, `u8` operation (6, `TRADE_DRAGMONEY_TRADE`), `u8` currency (0
  gold, 1 IMP, `CharacterTradeCurrency`), `u32` amount (`CharacterPrl.cpp:503-519`).

**Server**

- Gold: `CTradeSystem::AddMoney` (`CharTrade.cpp:735-814`). IMP: `CTradeSystem::AddIMP` (`CharTrade.cpp:647-733`).
  Each refuses a wrong id, a locked side ("Character item trade button confirmed, unable to make anymore changes!")
  and an operation that is not 6, with a notice. The amount replaces the amount of the side, with the own gold (IMP:
  the own IMP and 2000000) as the maximum. The server sends 819 to both players.

**Client**

- The Set button of the own gold row opens the quantity popup from 0 to the gold of the player.
  `TradeSession.SetGold` gives `SetTradeGoldCommand(kind, other id, gold)`, which the encoder sends with currency 0.
- **The original client** sends it from `btnGold` and its number box (`UITradeForm.cpp:191-231`).

**Gaps**

- The client sends no IMP (currency 1). The window has no IMP row. The original client has the IMP button `btnIMP`.

---

## Character trade (811)

**Type**

- S→C from the game server, opcode 811 (`CMD_MC_CHARTRADE`). Decoder: `TradeDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Trade/TradeDecoder.cs`).

**Payload**

- `u16` sub-command, then the body of the sub-command (`PacketCmd_SC.cpp:1552-1738`).

| Sub-command | Name | Reader | Event |
|---|---|---|---|
| 812 | `CMD_MC_CHARTRADE_REQUEST` | `CharacterTradeRequestNotice` | `TradeRequestedEvent` |
| 813 | `CMD_MC_CHARTRADE_CANCEL` | `CharacterTradeCancelNotice` | `TradeCancelledEvent` |
| 814 | `CMD_MC_CHARTRADE_ITEM` | `CharacterTradeItemNotice` | `TradeItemAddedEvent`, `TradeItemRemovedEvent` |
| 815 | `CMD_MC_CHARTRADE_PAGE` | `CharacterTradePageNotice` | `TradeStartedEvent` |
| 816 | `CMD_MC_CHARTRADE_VALIDATEDATA` | `CharacterTradeValidateDataNotice` | `TradeLockedEvent` |
| 817 | `CMD_MC_CHARTRADE_VALIDATE` | `CharacterTradeValidateNotice` | `TradeConfirmedEvent` |
| 818 | `CMD_MC_CHARTRADE_RESULT` | `CharacterTradeResultNotice` | `TradeFinishedEvent` |
| 819 | `CMD_MC_CHARTRADE_MONEY` | `CharacterTradeMoneyNotice` | `TradeGoldChangedEvent`, or `null` for IMP |

**Client**

- A sub-command with no reader, a type that is not 0 or 1 and an IMP amount return `null`: the bridge logs the
  packet and drops it.
- The client accepts each trade slot from 0 to 17. A slot outside them changes nothing.

---

## Trade request (811/812)

**Payload**

- `u16` 812, `u8` trade type, `u32` world id of the requester.

**Server**

- `CTradeSystem::Request` (`CharTrade.cpp:222-228`) is the only writer. It goes to the target only.

**Client**

- `TradeRequestedEvent(kind, requester id)`. `WorldScene.ReceiveTradeRequest` finds the requester in the characters in
  sight. `TradeSession.Request` adds a trade card to the invite queue (`InviteQueue`, `InviteKind.Trade`), the same
  queue as the party invites: the title "Trade request", the name of the requester and "asks you to trade". A second
  request of the same requester while its card is open adds no card.
- A trade card goes after 30 s (`InviteQueue.InviteSeconds`), the time of its meter, with no packet.
- A requester out of sight and a request of type 1 add no card: the client logs and drops them.
- **The original client** drops a request from a character out of sight (`UITradeForm.cpp:111-120`) and closes all
  other question boxes when it shows the request box (`UITradeForm.cpp:131`). The box has no time limit.

**Gaps**

- The trade card has a time limit of 30 s and the original box has none. The server keeps no request, so an accept
  after 30 s is still valid.
- A request while the player is not standing in the world (a map load) is dropped with no log.
- A map entry on another map removes the trade cards that are still open: the requesters stay on the old map.
- The ship trade request (type 1) is dropped. The server refuses all requests at sea on this build.

---

## Trade page (811/815)

**Payload**

- `u16` 815, `u8` trade type, `u32` world id of the acceptor, `u32` world id of the requester.

**Server**

- `CTradeSystem::Accept` (`CharTrade.cpp:473-480`) is the only writer. It goes to the requester and to the acceptor.

**Client**

- `TradeStartedEvent(kind, requester id, acceptor id)`. `WorldScene.OpenTrade` opens `TradeSession`, which removes
  all trade cards that are still in the queue (party cards stay), and closes the player menu and the Blacksmith
  window. `HudScreen.OpenTrade` closes the NPC shop, the sea trade and the black market windows, and opens the bag and
  the trade window next to it, with the two names. The other side shows empty blocked slots and a dash for the gold.
- No distance check closes the window, as in the original client.
- **The original client** opens the trade window and the bag (`UITradeForm.cpp:233-345`).

**Gaps**

- None.

---

## Trade cancel (811/813)

**Payload**

- `u16` 813, `u32` world id of the player who ends the trade.

**Server**

- `CTradeSystem::Cancel` (`CharTrade.cpp:558-566`) sends it to both players, with the id of the player who cancels:
  - after a cancel packet 315 (`CharacterPrl.cpp:485-490`);
  - at the death of a player in a trade (`CCharacter::Die`, `Character.cpp:1764-1770`), with the id of the dead
    player.
- `CTradeSystem::Clear` (`CharTrade.cpp:608-631`) sends it only to the other player, with the id of the player who
  leaves:
  - at the end play, a logout or a lost connection (`CPlayer::Finally`, `Player.cpp:102`, through
    `CCharacter::TradeClear`, `Character.cpp:241-262`);
  - at a map switch to another map (`CCharacter::SwitchMap`, `Character.cpp:456-460`, which frees the player). A
    switch on the same map does not end the trade.
- The success and the failure of a trade (818) end the trade with no 813. That is part of the trade window.

**Client**

- `TradeCancelledEvent(id)`. `WorldScene.CloseTrade` closes the trade window and the bag (`HudScreen.CloseTrade`),
  closes `TradeSession` and writes "You have cancelled the trade"
  when the id is the id of the own character, else "Target has cancelled trade", in the system feed. The notice
  shows also when no trade is open, as in the original client.
- A map entry on another map closes the trade with no notice, because the server sends no 813 to the player who
  leaves.
- A cancel while the player is not standing in the world (a map load) closes the trade with no notice.
- **The original client** writes the same notices and closes the trade window (`UITradeForm.cpp:603-611`).

**Gaps**

- None for the packet.

---

## Trade item (811/814)

**Payload**

- `u16` 814, `u32` world id of the side, `u8` operation (`PacketCmd_SC.cpp:1581-1676`):
  - 3, back to the bag: `u8` bag slot, `u8` trade slot, `u8` count (the count of the 316 packet);
  - 4, into the trade: `u16` item id, `u8` bag slot, `u8` trade slot, `u8` count, `u16` item type, then:
    - item type 43 (ship deed): `u8` 1 and the boat data, or `u8` 0. The boat data is `string` name, `u16` ship id,
      `u16` level, `u32` experience, HP, maximum HP, SP, maximum SP, minimum attack, maximum attack, defense, speed
      and shoot speed, `u8` used cargo slots, `u8` cargo capacity, `u32` price (`CharacterTradeBoat`);
    - another item type: the item data, `u16` endure and maximum endure, `u16` energy and maximum energy, `u8` forge
      level, `u8` valid, `u8` tradable, `u32` expiration, `u32` forge parameter, `u32` instance id, `u8` 1 and 5
      instance attributes (`u16` id, `u16` value), or `u8` 0 (`ItemGrid.ReadTradeContent`).
  - Another operation: the reader throws. The original client shows a message box and stops the packet.

**Server**

- `CTradeSystem::AddItem` (`CharTrade.cpp:938-947` back to the bag, `CharTrade.cpp:1103-1183` into the trade). It
  goes to both players.

**Client**

- Into the trade: `TradeItemAddedEvent(side id, trade slot, bag slot, item)`. The item is the bag item of the item
  data (`BagSyncMapper.ToBagItem`), with a need level of 0, so the tooltip shows the level of the item table. A ship
  deed is a bag item with only the item id and the count.
- Back to the bag: `TradeItemRemovedEvent(side id, trade slot, bag slot)`.
- `TradeSession.AddItem` and `RemoveItem` change the side of the id. `HudScreen.RefreshTrade` shows the side in the
  trade window and greys out the own bag items that are in the trade (`InventoryWindow.SetUsedBagSlots`) until the
  trade ends. An item of the other side shows the normal item tooltip from the item data.
- **The original client** adds the item with `NetTradeAddItem` or `NetTradeAddBoat` and greys out the bag slot
  (`UITradeForm.cpp:347-410`).

**Gaps**

- The count of an item back to the bag is read and dropped: `TradeItemRemovedEvent` has no count.
- The boat data is read and dropped. The tooltip of a ship deed shows the item table data only. The original client
  shows the boat data in the hint of the deed. The boat information of a right-click on a ship deed is not in the
  client.
- A ship deed with no boat data shows in the window. The original client adds no item for it.

---

## Trade lock (811/816)

**Payload**

- `u16` 816, `u32` world id of the side that locks (`PacketCmd_SC.cpp:1684-1689`).

**Server**

- `CTradeSystem::ValidateItemData` (`CharTrade.cpp:1265-1277`) sends it to the other player only.

**Client**

- `TradeLockedEvent(id)`. `TradeSession.ReceiveLock` locks the side. When the other player locks, the items and the
  gold of the other side show, and its Locked box is on. When both sides are locked, Confirm is on.
- **The original client** shows the items and the gold of the other side, and turns on its check box
  (`UITradeForm.cpp:512-529`).

**Gaps**

- None.

---

## Trade confirm (811/817)

**Payload**

- `u16` 817, `u32` world id of the side that confirms (`PacketCmd_SC.cpp:1690-1695`).

**Server**

- `CTradeSystem::ValidateTrade` (`CharTrade.cpp:2140-2154`) sends it to the other player only, when the other side
  has not confirmed yet.

**Client**

- `TradeConfirmedEvent(id)`. `TradeSession.ReceiveConfirm` marks the side, and its Confirmed box is on.
- **The original client** turns on the check box of the other side (`UITradeForm.cpp:531-543`).

**Gaps**

- None.

---

## Trade result (811/818)

**Payload**

- `u16` 818, `u8` result: 7 (`TRADE_SUCCESS`) or 8 (`TRADE_FAILER`) (`PacketCmd_SC.cpp:1696-1708`).

**Server**

- `CTradeSystem::ValidateTrade` sends it to both players and ends the trade with no 813:
  - 8 when a side has fewer free bag slots than the items of the other side (`CharTrade.cpp:1441-1476`), with the
    notices "Target inventory space insufficient, trade failed!" and "Insufficient inventory space, trade failed!";
  - 8 when the save of the trade fails (`CharTrade.cpp:1994-2014`);
  - 7 after the trade (`CharTrade.cpp:2131-2138`), after the gold notices and the bag and attribute syncs.

**Client**

- `TradeFinishedEvent(is successful)`: successful only for 7, as in the original client. `WorldScene.FinishTrade`
  closes the trade window and the bag and closes `TradeSession` (`TradeSession.Finish`):
  - 7: when the free bag slots are fewer than the items of the other side, the screen and the System channel show
    "You do not have enough inventory slot. Items might drop on the ground". Then the System channel shows "Trade
    successful".
  - Another value: the System channel shows "Inventory is full. Trade is cancelled".
- The bag and the gold change from the bag sync and the attribute sync that come before 818.
- **The original client** shows the same notices (`UITradeForm.cpp:545-562`).

**Gaps**

- The bag sync comes before 818, so the free bag slots already hold the items of the other side. The bag slot
  warning can show after a trade that put all items in the bag, as in the original client.
- A failure of the save also shows "Inventory is full. Trade is cancelled", as in the original client.

---

## Trade money (811/819)

**Payload**

- `u16` 819, `u32` world id of the side, `u32` amount, `u8` currency: 0 gold, 1 IMP (`PacketCmd_SC.cpp:1568-1580`).

**Server**

- `CTradeSystem::AddMoney` (`CharTrade.cpp:805-812`) with currency 0, and `CTradeSystem::AddIMP`
  (`CharTrade.cpp:723-730`) with currency 1. It goes to both players.

**Client**

- Gold: `TradeGoldChangedEvent(id, gold)`. `TradeSession.ChangeGold` sets the gold of the side, and the gold row of
  the side shows it. The gold of the other side shows only after the other player locks.
- IMP: the decoder returns `null`, and the bridge logs and drops the packet.
- **The original client** shows the gold or the IMP of the side (`UITradeForm.cpp:412-449`).

**Gaps**

- IMP is not in the client: the decoder drops 819 with currency 1, the window has no IMP row, and the client does not
  read the IMP update 611 that the server sends after a trade with IMP.
