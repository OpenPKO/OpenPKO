# NPC shop packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the NPC shop: the trade page (805) and the request trade packet with the trade item sub-command
  (308 with 309) for a buy and for a sale.
- The client uses the term "NPC shop" (`GLOSSARY.md`). The protocol layer keeps the legacy names (`TradePage`,
  `TradeBuyRequest`, `TradeSaleRequest`).
- The reader and the writers are pinned on bytes built by hand from the confirmed C++ source and the Lua scripts. No
  capture from the server pins them yet.
- The server sends no result of a buy or a sale. `CMD_MC_TRADERESULT` (806) and `CMD_MC_TRADE_UPDATE` (809) have no
  sender. The result comes as a bag sync (`SynKitbagNew(enumSYN_KITBAG_FROM_NPC)`, a `BagChangedEvent`), a gold
  attribute sync (`SynAttr(enumATTRSYN_TRADE)`) and a system notice (517) with the count and the money.
- Sea trade (trade type 2 of 805, 807, 808, `ROLE_TRADE_BUY_GOODS`, `ROLE_TRADE_SALE_GOODS`,
  `ROLE_TRADE_SELECT_BOAT`) is in [sea-trade.md](sea-trade.md). The black market and the NPC exchange (51, 571-575)
  are in [black-market.md](black-market.md).

---

## Trade page (805)

**Types**

- Reader: `TradePage` (`Messages/Trade/TradePage.cs`) with `TradePageItems` and `TradeGoods`, through
  `TradePageDecoder` (`src/OpenPKO.Client.LegacyBridge/NpcShop/TradePageDecoder.cs`).

**Payload**

- `u32` NPC world id, `u8` trade type, `u32` parameter, `u8` page count, then for each page: `u8` page type, `u8`
  item count, then the items.
- Trade type (`TRADE_OPTYPE`, `RoleCommon.h:108-119`): 0 `TRADE_SALE`, 1 `TRADE_BUY`, 2 `TRADE_GOODS`.
- Page type (`TRADE_ITEMTYPE`, `RoleCommon.h:122-129`): 0 weapon, 1 defence, 2 other, 3 synthesis.
- An item of trade type 0 or 1 is a `u16` item id. An item of trade type 2 is a `u16` item id, `u16` count, `u32`
  price and `u8` level.
- An item id of `0xFFFF` (`ROLE_INVALID_ID` -1, `MisSdk/NpcSdk.lua:59`) is a slot with no item. The index of the
  items after it does not change.
- The reader reads at most 120 items of a page (`ROLE_MAXNUM_TRADEITEM`, `RoleCommon.h:25`), as the original client
  does (`SC_TradeInfo`, `PacketCmd_SC.cpp:1448-1488`). Confirmed against the original client.

**Server**

- `SendTradePage` (`MisSdk/NpcSdk.lua:664-729`), through `TradePage` (`:871-874`). The script writes the pages
  `Trade[1]` to `Trade[4]` up to the first missing one. `InitTrade` (`MisSdk/ScriptSdk.lua:303-331`) always makes the
  four pages in the order weapon, defence, other, synthesis, so a shop NPC sends four pages, also pages with no items.
  The script clamps an item count above 120 to 120 (`:690-692`).
- `BuyPage` (`MisSdk/NpcSdk.lua:881-884`) sends trade type 1 (`TRADE_BUY`) with parameter 0. The NPC scripts call
  it from the "Trade" option: 39 options in `MisScript/NpcScript01.lua`, 1 in `NpcScript03.lua`, 2 in
  `NpcScript04.lua`, 5 in `NpcScript08.lua`.
- `SalePage` (`MisSdk/NpcSdk.lua:876-879`) sends trade type 0 (`TRADE_SALE`). Its only calls are commented out
  (`MisScript/NpcScript01.lua:462`, `:468`).
- No C++ code writes 805.

**Client**

- **Trade type 0 or 1:** `TradePageDecoder` gives `NpcShopOpenedEvent(NpcId, Pages)`. Each page is an
  `NpcShopPage(Kind, ItemIds)` with the kind `Weapons`, `Armor`, `Other` or `Synthesis`, and `null` for an item id of
  `0xFFFF`. A page of an unknown type is dropped. `WorldScene.OpenNpcShop` closes the NPC dialog, opens
  `NpcShopSession` with the NPC name and calls `HudScreen.OpenNpcShop`. The HUD opens the inventory window and the
  shop window at its left, 8 px from it and level with it. `NpcShopSession` keeps the weapon, defence and other pages
  that have an item, in that order. The window shows one text tab for each page, and no tab row for one page.
- **Trade type 2 (sea trade):** the decoder gives `SeaTradeOpenedEvent`. See
  [sea-trade.md](sea-trade.md#trade-page-805-trade-type-2).
- **The original client** opens the Item Trade window for type 0 and 1 (`NetShowTrade`, `NetProtocol.cpp:1719-1731`,
  and `CNpcTradeMgr::ShowTradePage`, `UINpcTradeForm.cpp:54-159`) and the sea trade window for type 2.

**Gaps**

- The parameter is read and dropped for trade type 0 and 1, which send 0. Trade type 2 uses it as the ship world
  id.
- The synthesis page is read and not shown.
- The original client does not read the rest of a page of an unknown type (`PacketCmd_SC.cpp:1482-1484`), so the next
  bytes are read as a page type. Our reader reads every page in the same form and the bridge drops the unknown one.
  The server sends only types 0 to 3.

---

## Request trade (308) with the trade item sub-command (309): buy

**Types**

- Writer: `TradeBuyRequest` (`Messages/Trade/TradeBuyRequest.cs`) through `BuyShopItemEncoder`.

**Payload**

- `u32` NPC world id, `u16` sub-command `CMD_CM_TRADEITEM` (309), `u8` `ROLE_TRADE_BUY` (1), `u8` page, `u8` index
  in the page, `u8` bag slot, `u8` count. Confirmed against the original client (`CS_Buy`, `PacketCmd_CS.cpp:361-374`)
  and the Lua handler (`MisSdk/NpcSdk.lua:1741-1757`).

**Server**

- `CharacterPrl.cpp:386-410` drops the request with no answer when the player trades, is on a ship, has a stall, has
  no talk control, has a locked bag or has no item control. It gives the packet to the NPC (`CNpc::MsgProc`), then to
  the Lua `MsgProc` (`MisSdk/NpcSdk.lua:1358`).
- `MsgProc` refuses a shop that is not a normal trade (`trade.tp ~= TRADE_NOMAL`, `:1742-1746`) with a system notice,
  and drops a count of 0 (`:1752-1754`).
- `Buy` (`MisSdk/NpcSdk.lua:975-987`) finds the item as `trade[page + 1].item[index + 1]`. The page byte is the
  position of the page in the `Trade` table. `InitTrade` makes it equal to the page type. A missing item gets the
  system notice "Buy:function parameter error!".
- `CCharacter::SafeBuy` (`Character.cpp:2802-2951`) refuses with a system notice: a locked bag, a trade, a stall, a
  book being read, an unknown item, a count of 0, a count above the stack limit of the item, a bag slot past the bag
  capacity, a bag slot that holds the same item that does not stack, too little gold, or a total of more than
  2,000,000,000.
- The server ignores the bag slot for the place of the items: `KbPushItem` pushes to `defKITBAG_DEFPUSH_POS`
  (`Kitbag.h:50`), the first stacks and free slots. With a full bag it buys as many as fit, and with none it sends
  the notice "inventory is full". It takes the gold of the items it pushed, then sends the bag sync, the gold sync and
  a system notice.

**Client**

- **Click on a shop item:** `NpcShopWindow` emits `ShopItemClicked`. `HudScreen` calls `NpcShopSession.PrepareBuy` and opens
  `NpcShopTradeBox` next to the shop item cell. The count starts at the largest count: the lowest of gold ÷ price, the
  stack limit, the room in the bag and 255. The bag slot is the first stack of the same item that has room, else the first
  free slot (`CharacterInventory.FindBagSlotFor`).
- **Drag of a shop item onto a bag cell:** the bag cell takes the drop when it is free or holds a stack of the same item
  with room (`CharacterInventory.CanAddToBagSlot`). `InventoryWindow` emits `ShopItemDropped` and the trade box opens next
  to that bag cell, with that bag slot.
- **Right-click on a shop item:** buys one, with no box.
- **Buy or Enter in the box:** `HudScreen` emits `NpcShopBuyRequested`, and `WorldScene.BuyShopItem` sends
  `BuyShopItemCommand(NpcId, Page, Index, BagSlot, Count)` from `NpcShopSession.Buy`. The page byte is the page kind.
- **Refusals before the send:** less gold than one item shows the toast "Not enough gold"; no room in the bag shows
  the toast "Your bag is full". No packet goes out.
- **The original client** puts a stackable item on the first bag slot that holds the same item, else on the slot of
  the drop (`CNpcTradeMgr::LocalBuyFromNpc`, `UINpcTradeForm.cpp:384-451`), and uses a Yes/No box for an item that
  does not stack.

**Gaps**

- The client does not wait for an answer.
- The client does not check the total limit of 2,000,000,000 gold.

---

## Request trade (308) with the trade item sub-command (309): sale

**Types**

- Writer: `TradeSaleRequest` (`Messages/Trade/TradeSaleRequest.cs`) through `SellBagItemEncoder`.

**Payload**

- `u32` NPC world id, `u16` sub-command `CMD_CM_TRADEITEM` (309), `u8` `ROLE_TRADE_SALE` (0), `u8` bag slot, `u8`
  count. Confirmed against the original client (`CS_Sale`, `PacketCmd_CS.cpp:348-359`) and the Lua handler
  (`MisSdk/NpcSdk.lua:1727-1740`).

**Server**

- The same drops and refusals as the buy up to `MsgProc` (`CharacterPrl.cpp:386-410`, `MisSdk/NpcSdk.lua:1728-1738`).
- `Sale` (`MisSdk/NpcSdk.lua:940-960`) refuses a locked bag or a player in a fight state with a system notice, and
  calls `SafeSale`.
- `CCharacter::SafeSale` (`Character.cpp:2611-2749`) refuses with a system notice: a locked bag, a trade, a stall, a
  book being read, a bag slot past the bag capacity, an unknown item, an item that cannot be traded, an item with a
  database id, an empty slot, or a count above the stack. It pops the count and pays half the item price for each
  item (`(price >> 1) * count`). A ship deed (item type 43) is paid with half the ship price. It then sends the
  gold sync, a system notice and the bag sync.

**Client**

- **Right-click on a bag item while the shop is open:** the item menu opens with "Sell" as its first entry. "Sell"
  makes `InventoryWindow` emit `BagItemSellRequested`. `HudScreen` calls `NpcShopSession.PrepareSale` and opens the
  trade box next to the bag cell, with the count at the full stack and half the item price for each item.
- **Shift + left click on a bag item while the shop is open:** at the release of the button, with no drag started,
  `InventoryWindow` emits `BagItemQuickSellRequested`. `HudScreen` calls `NpcShopSession.PrepareSale` and emits
  `NpcShopSellRequested` with the full stack, at most 255, with no trade box and no confirmation. Shift + left drag
  splits the stack.
- **Drag of a bag item onto the shop window:** the window border shows the focus ring while the item is over the
  window. A drop on a shop cell opens the box next to that cell; a drop on the window outside a cell opens it at the
  pointer.
- **Sell or Enter in the box:** `HudScreen` emits `NpcShopSellRequested`, and `WorldScene.SellBagItem` sends
  `SellBagItemCommand(NpcId, BagSlot, Count)` from `NpcShopSession.Sell`.
- **The original client** opens the same count box (`CNpcTradeMgr::LocalSaleToNpc`, `UINpcTradeForm.cpp:453-492`).

**Gaps**

- The client does not check that the item can be traded. The server refuses with a system notice, which shows as a
  toast.
- The count byte limits a sale to 255 items. A larger stack sells in more than one sale.
- The trade box shows half the item price also for a ship deed. The server pays half the ship price.
