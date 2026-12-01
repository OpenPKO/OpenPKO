# Player trade packets

See [README.md](README.md) for the file path conventions. `CharTrade.cpp` is `CTradeSystem`
(`sources/Server/GameServer/src/CharTrade.cpp`). The original client code is `CTradeMgr` (`UITradeForm.cpp`) and the
player menu `CStartMgr::PopMenu` and `_evtPopMenu` (`UIStartForm.cpp`).

## Summary

- A player asks a player near for a trade (312). The server sends the request (811 with sub-command 812) to the
  target only. The target accepts (313), and the server sends the trade page (811/815) to both players. Each player
  can cancel (315), and the server sends the cancel (811/813) to both.
- The legacy protocol calls it the character trade (`CHARTRADE`). The protocol layer keeps that name
  (`src/Top.Legacy.Protocol/Messages/CharacterTrade`). The client messages (`src/Top.Client.Messages/Trade`), the
  bridge (`src/Top.Client.LegacyBridge/Trade`) and the client (`src/Top.Client/Features/Trade`) use "trade".
- Each packet has the trade type: 0 `TRADE_CHAR` (two characters on land) or 1 `TRADE_BOAT` (two ships, the cargo
  trade). The client maps them to `TradeKind.Character` and `TradeKind.Ship` (`TradeKindMapper`). The client asks
  only for the character trade. The server refuses each request at sea, so the ship trade does not start on this
  build.
- The trade window is not in the client yet. The client keeps the open trade as `TradeSession` (kind, requester,
  acceptor) and drops the sub-commands of the trade window (814, 816-819).
- The 811 decoder (`TradeDecoder`) reads the sub-command first (`PacketReader.PeekUShort`) and then the reader of
  that sub-command. Each reader checks its own sub-command.
- `CharacterTradeNoticeTests` pins the readers of 812, 813 and 815 on bytes that the test server sent: one player
  asks, the other accepts, the first cancels. The world ids in the packets are the ids of the two characters.
- A check on the test server with two connections confirmed:
  - 312 reaches only the target as 812, with the id of the requester. The requester gets no packet.
  - 815 reaches both players with the same body: the acceptor id first, then the requester id.
  - 315 from either player gives 813 to both players, with the id of the player who sent 315.
  - A request of a character below level 6 gets the notice "Level too low,unable to trade!" and no 812.
  - An accept (313) with the id of a player near starts a trade also when that player sent no request, also a player
    below level 6 (see Gaps of 313).
  - End play of one player gives 813 to the other player only, with the id of the player who left.

### Server state

- `CTradeSystem::Accept` (`CharTrade.cpp:242-483`) makes the trade data, sets it on both main characters, adds state
  85 (`SSTATE_TRADE`, `TradeAction`, `Character.h:253`) to both and locks both bags (`CKitbag::Lock`). The state 85
  comes to the client as a skill state change.
- A request makes no server state: the server keeps no list of the requests. 313 needs no request before it.
- `Cancel` (`CharTrade.cpp:485-574`) and `Clear` (`CharTrade.cpp:576-645`) unlock both bags, reset the item states,
  remove the trade data and remove state 85.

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
  (`PlayerMenu.Open`), when `TradeRequestRule.Check` gives `None`: the main character and the target are both on land,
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

- Esc (`WorldScene.StepBack`) while a trade is open, after the game menu and the fight invite. `TradeSession.Cancel`
  gives `CancelTradeCommand(kind, id)` with the requester id when the main character accepted, else the acceptor id,
  as the original client does (`UITradeForm.cpp:153-166`). It gives the command one time only for each trade
  (`TradeSession.CanCancel`): a second Esc sends nothing and goes on to the next window or the game menu. The trade
  stays open until 813 comes.
- **The original client** sends 315 from the close and No buttons of the trade window, and from `CloseAllForm`
  (`UITradeForm.cpp:649-656`, always with the requester id).

**Gaps**

- None for the packet. The trade window adds the other cancel sites.

---

## Character trade (811)

**Type**

- S→C from the game server, opcode 811 (`CMD_MC_CHARTRADE`). Decoder: `TradeDecoder`
  (`src/Top.Client.LegacyBridge/Trade/TradeDecoder.cs`).

**Payload**

- `u16` sub-command, then the body of the sub-command (`PacketCmd_SC.cpp:1552-1738`).

| Sub-command | Name | Reader | Event |
|---|---|---|---|
| 812 | `CMD_MC_CHARTRADE_REQUEST` | `CharacterTradeRequestNotice` | `TradeRequestedEvent` |
| 813 | `CMD_MC_CHARTRADE_CANCEL` | `CharacterTradeCancelNotice` | `TradeCancelledEvent` |
| 814 | `CMD_MC_CHARTRADE_ITEM` | none | `null` |
| 815 | `CMD_MC_CHARTRADE_PAGE` | `CharacterTradePageNotice` | `TradeStartedEvent` |
| 816-819 | validate data, validate, result, money | none | `null` |

**Client**

- A sub-command with no reader and a type that is not 0 or 1 return `null`: the bridge logs the packet and drops it.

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
  all trade cards that are still in the queue (party cards stay), and closes the player menu.
- **The original client** opens the trade window and the bag (`UITradeForm.cpp:233-345`).

**Gaps**

- No trade window opens. The bags of both players stay locked on the server until the cancel.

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

- `TradeCancelledEvent(id)`. `WorldScene.CloseTrade` closes `TradeSession` and writes "You have cancelled the trade"
  when the id is the id of the own character, else "Target has cancelled trade", in the system feed. The notice
  shows also when no trade is open, as in the original client.
- A map entry on another map closes the trade with no notice, because the server sends no 813 to the player who
  leaves.
- A cancel while the player is not standing in the world (a map load) closes the trade with no notice.
- **The original client** writes the same notices and closes the trade window (`UITradeForm.cpp:603-611`).

**Gaps**

- None for the packet.
