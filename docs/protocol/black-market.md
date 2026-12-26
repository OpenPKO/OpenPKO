# Black market packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the black market window: the exchange data (571 and 575), the exchange update (573), the exchange
  answer (572) and the request trade packet (308) with the black market exchange sub-command (51).
- The client uses the terms "black market window" and "black market exchange" (`GLOSSARY.md`). The protocol layer
  keeps the legacy names (`BlackTrade`, `BlackMarketExchangeList`, `BlackMarketExchangeRequest`,
  `BlackMarketExchangeAnswer`).
- Both server paths (571 and 575) open the same window, as in the original client (`frmBlackTrade`,
  `CBlackTradeMgr`).
- The readers and the writer are pinned on bytes built by hand from the C++ source and the Lua scripts. No capture
  from the server pins them yet, and no live check with the Wood Processing Merchant (575) is done yet.
- `CMD_MC_BLACKMARKET_TRADEUPDATE` (574) is the NPC shop refresh, not part of this window, and is not read.

---

## Exchange data (571 and 575)

**Types**

- Reader: `BlackMarketExchangeList` (`Messages/Trade/BlackMarketExchangeList.cs`) with `BlackTrade`, through
  `BlackMarketDecoder.DecodeOpened` (571) and `BlackMarketDecoder.DecodeOpenedWithoutTimeValues` (575)
  (`src/OpenPKO.Client.LegacyBridge/BlackMarket/BlackMarketDecoder.cs`).

**Payload**

- `u32` NPC world id, `u16` exchange count, then for each exchange: `u16` give item id, `u16` give count, `u16`
  receive item id, `u16` receive count.
- 571 has one more `u16` time value after each exchange. 575 has none, and the reader sets it to 0. Confirmed
  against the original client (`SC_BlackMarketExchangeData` and `SC_ExchangeData`, `PacketCmd_SC.cpp:2825-2876`).

**Server**

- 575: `SendExchangeXData` (`MisSdk/NpcSdk.lua:126-146`) with the `ExchangeDataX` table of the NPC script, from an NPC
  option (`MsgProc`). The NPC scripts use it in four options (`MisScript/NpcScript01.lua:9138`, `:9226`, `:9247`,
  `:9278`), for example "Have a look at your item." of the Wood Processing Merchant in Argent.
- 571: `SendExchangeData` (`MisSdk/NpcSdk.lua:103-124`) with the global `Exchange` table. The only NPC option for it
  is commented out (`MisScript/NpcScript03.lua:2699`).
- No C++ code writes 571 or 575.

**Client**

- The decoders give `BlackMarketOpenedEvent(NpcId, Exchanges)`. `WorldScene.OpenBlackMarket` closes the NPC dialog,
  opens `BlackMarketSession` with the NPC name and calls `HudScreen.OpenBlackMarket`. The HUD opens the inventory and
  the black market window at its left. Opening it closes the NPC shop and the sea trade window, and opening those
  closes it.
- `BlackMarketWindow` (canvas A1): the black market exchanges on top, a "Received" grid under them, 8 columns each.
  A top cell shows the receive item and count. The tooltip shows the cost ("3 x Item"). An exchange is dim when the
  bag does not hold the give count of the give item (`CharacterInventory.CountInBag`).
- **Close:** the close button, Escape, a walk out of the dialog range of the NPC, a server talk close (803) of the
  same NPC, a change of the main character and a map entry. Closing clears the "Received" grid.

**Gaps**

- The time value is kept and sent back in the request. The server does not use it.

---

## Exchange update (573)

**Types**

- Reader: `BlackMarketExchangeList` with time values, through `BlackMarketDecoder.DecodeChanged`.

**Payload**

- The 571 layout (`SC_BlackMarketExchangeUpdate`, `PacketCmd_SC.cpp:2878-2912`).

**Server**

- `SendExchangeUpdateData` (`MisSdk/NpcSdk.lua:148-170`) with the global `Exchange` table, to all players near the
  NPC (`SynPacket`). Its only caller is `UpdateGoodsKinds` (`MisSdk/ScriptSdk.lua:781-822`), which makes a new random
  table (`DoExchange`, `:651-681`). It runs on the NPC trigger 53 (`MisScript/NpcDefine.lua:322-324`).

**Client**

- `BlackMarketExchangesChangedEvent(NpcId, Exchanges)`. `BlackMarketSession.Change` applies it only while the window
  is open for the same NPC, as the original client does. Then `HudScreen.RefreshBlackMarket` shows the window again.

**Gaps**

- A confirm box that is open during an update keeps only the index. The confirm sends the exchange at that index in
  the new list, which can be a different exchange than the question names.

---

## Request trade (308) with the black market exchange sub-command (51)

**Types**

- Writer: `BlackMarketExchangeRequest` (`Messages/Trade/BlackMarketExchangeRequest.cs`) through
  `ExchangeBlackMarketItemsEncoder` for `ExchangeBlackMarketItemsCommand`.

**Payload**

- `u32` NPC world id, `u16` `CMD_CM_BLACKMARKET_EXCHANGE_REQ` (51), `u16` time value, `u16` give item id, `u16`
  give count, `u16` receive item id, `u16` receive count, `u16` exchange index. Confirmed against the original client
  (`CS_BlackMarketExchangeReq`, `PacketCmd_CS.cpp:418-432`) and the Lua handler (`MisSdk/NpcSdk.lua:1704-1724`).

**Server**

- The drops of `CharacterPrl.cpp:387-391` (trade, ship, stall, no talk control, locked bag, no item control).
- When the server loads `Addons/npcexploit.lua`, its `MsgProc` drops the request with no notice when the last NPC page
  of the player is not the exchange data of that NPC (`Addons/npcexploit.lua:512-520`).
- `MsgProc` sends the notice "Inventory is binded. Unable to redeem" for a locked bag and "Insufficent inventory space
  to redeem" for a bag with no free slot, and sends no answer.
- `CCharacter::ExchangeReq` (`Character.cpp:2751-2800`): a player that does not have the give items gets a system
  notice and 572 with 0. An exchange that is not on the `ChangeItemList` whitelist (`Can_Exchange`,
  `calculate/functions.lua:5200`) gets a system notice and no answer. Else it takes the give items, adds the receive
  items to the bag and sends 572 with 1.

**Client**

- **Drag of an exchange onto the "Received" grid, or a right-click on an exchange:** `BlackMarketWindow` emits
  `ExchangeRequested`. `HudScreen.RequestBlackMarketExchange` checks with `BlackMarketSession.Exchange`, each with a toast
  and no packet: not enough give items ("You do not have enough items for this exchange"), a locked bag ("Your bag is
  locked."), no free bag slot ("Your bag is full"). Else the confirm box opens ("Give N x A for M x B?").
- **Confirm:** one confirm is one exchange, with no count. `HudScreen` emits `BlackMarketExchangeRequested`, and
  `WorldScene.ExchangeBlackMarketItems` sends the command with the exchange and its index.

**Gaps**

- The client does not know the `ChangeItemList` whitelist. An exchange that is not on it gets only a system notice.

---

## Exchange answer (572)

**Types**

- Reader: `BlackMarketExchangeAnswer` (`Messages/Trade/BlackMarketExchangeAnswer.cs`) through
  `BlackMarketDecoder.DecodeAnswer`.

**Payload**

- `u8` done (1) or failed (0). With 1: `u16` give item id, `u16` give count, `u16` receive item id, `u16` receive
  count. Confirmed against the original client (`SC_BlackMarketExchangeAsr`, `PacketCmd_SC.cpp:2914-2931`).

**Server**

- `CCharacter::ExchangeReq` (`Character.cpp:2763` with 0, `:2791` with 1), to the player only (`ReflectINFof`).

**Client**

- **Done:** `BlackMarketExchangedEvent(Exchange)`. `BlackMarketSession.Receive` adds the exchange to the "Received"
  grid while the window is open, and the window shows it. The items go into the bag through the bag sync, which also
  changes the dim states.
- **Failed:** `BlackMarketExchangeFailedEvent`. While the black market window is open, `WorldScene` shows the toast
  "Exchange failed". The server notice shows too.
- **The original client** reads nothing after a failed answer, and does not show a message for it.

**Gaps**

- 572 has no NPC id. The client adds a done exchange to the open window, also when the request came from a different
  NPC.
