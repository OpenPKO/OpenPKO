# Sea trade packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the sea trade: the trade page (805) of trade type 2 (`TRADE_GOODS`), the trade data (807), all
  trade data (808), and the request trade packet (308) with the trade item sub-command (309) of type 2
  (`ROLE_TRADE_SALE_GOODS`), 3 (`ROLE_TRADE_BUY_GOODS`) and 4 (`ROLE_TRADE_SELECT_BOAT`).
- The ship pick before the trade page uses the trade list (type 0) of [BerthList (841)](ships.md#berthlist-841).
- The client uses the terms "sea trade window", "sea trade item", "Commerce Permit" and "sale tax" (`GLOSSARY.md`).
  The protocol layer keeps the legacy names (`TradeGoods`, `TradeGoodsBuyRequest`, `TradeGoodsSaleRequest`,
  `TradeBoatSelectRequest`, `TradeData`).
- The readers and the writers are pinned on bytes built by hand from the C++ source and the Lua scripts. No capture
  from the server pins them yet.
- The server sends no result packet of a buy or a sale. The result is the cargo sync of the ship
  (`SynKitbagNew(enumSYN_KITBAG_FROM_NPC)`, a `BagChangedEvent` with the ship world id), the gold attribute sync and
  system notices (517).
- When the server loads `Addons/npcexploit.lua` (`Addons/_index.lua:10`), its `MsgProc` drops a ship pick, a buy and
  a sale with no notice when the last NPC page of the player is not the trade list or the trade page of that NPC
  (`Addons/npcexploit.lua:541-549`).

---

## Trade page (805), trade type 2

**Types**

- Reader: `TradePage` (`Messages/Trade/TradePage.cs`) with `TradePageItems` and `TradeGoods`, through
  `TradePageDecoder` (`src/Top.Client.LegacyBridge/NpcShop/TradePageDecoder.cs`), which gives the type 2 page to
  `SeaTradeDecoder.ToOpened` (`src/Top.Client.LegacyBridge/SeaTrade/SeaTradeDecoder.cs`).

**Payload**

- The layout of [Trade page (805)](npc-shop.md#trade-page-805). The parameter is the world id of the picked ship.
- Each item is a `u16` item id, `u16` count (the stock), `u32` current price and `u8` level (the Commerce Permit
  level that the buy needs).
- Page 0 is the sale list of the NPC (what the player buys). Page 1 is the purchase list (what the NPC buys from the
  cargo, at the current price of the entry).

**Server**

- `TradeGoods` (`MisSdk/NpcSdk.lua:891-901`) after a ship pick (`MsgProc`, `:1797-1800`). `GetBoatID` finds the ship
  of the index. A bad index gives the system notice "ship trade option error, does not find target ship index p!index
  = N" and no page. Else `TradePage` (`:871-874`) sends 805 with `TRADE_GOODS` and the ship world id as the
  parameter, through `SendTradePage` (`:664-729`).
- The pages come from `SaleGoodsData` and `BuyGoodsData` (`MisSdk/ScriptSdk.lua:549`, `:683`) of the NPC script.
  `BuyGoodsData` sets the current price to the base price plus a random part of the price range.

**Client**

- `SeaTradeDecoder.ToOpened` gives `SeaTradeOpenedEvent(NpcId, ShipId, Items)`. `Items.Sale` and `Items.Purchase`
  are the pages of page type 0 and 1, with `null` for an item id of `0xFFFF`. A missing page is an empty list.
- `WorldScene.OpenSeaTrade` drops a page for a ship that is not in the own ships of the player, with a warning. Else
  it closes the NPC dialog, opens `SeaTradeSession` with the NPC name and the ship name, and calls
  `HudScreen.OpenSeaTrade` with the cargo of the ship (`ShipCargoRegistry`).
- `SeaTradeWindow` (canvas A1): the sea trade items of the NPC on top, the cargo of the ship under them, 8 columns
  each. The cargo bar names the ship and counts the used places. The inventory does not trade here. Opening the sea
  trade window closes the NPC shop and the black market window, and opening those closes it.
- A sea trade item with a level above the Commerce Permit level is dim, and its tooltip says "Needs a level N
  Commerce Permit". The tooltip shows the current price as the trade value and the stock.
- A cargo item that is not on the purchase list is dim, and its tooltip says "This NPC does not buy this item". The
  tooltip of a cargo item that the NPC buys shows the price after the sale tax as the trade value.
- **Commerce Permit:** `CommercePermit.Find` reads the level (`Energy`, `sEnergy[0]`) and the tax points
  (`MaxEnergy`, `sEnergy[1]`) of the first bag item of item type 45, as `CCharacter::GetTradeItemData`
  (`Character.cpp:4107-4126`) does.
- **Close:** the close button, Escape, a walk out of the dialog range of the NPC, a server talk close (803) of the
  same NPC, a change of the main character and a map entry. A launch makes the ship the main character, so the
  change of the main character closes the window. The salvage list holds only sunk ships and the trade list only
  live ships, so a salvage is never of the trade ship. The own ships change only at a map entry, and a map entry
  closes the window.

**Gaps**

- The level of an entry is read only from 805 and 808. 807 has no level, so a change keeps the level of the entry.

---

## Trade data (807)

**Types**

- Reader: `TradeData` (`Messages/Trade/TradeData.cs`) through `SeaTradeDecoder.DecodeItem`.

**Payload**

- `u32` NPC world id, `u8` page, `u8` index in the page, `u16` item id, `u16` count, `u32` price. Confirmed against
  the original client (`SC_TradeData`, `PacketCmd_SC.cpp:1393-1404`).

**Server**

- `SendGoodsData` (`MisSdk/NpcSdk.lua:1110-1138`), from `BuyGoods` (`:1100-1104`) after each buy that
  `SafeBuyGoods` accepts. It writes page 0 and the index of the sale item, with the stock after the buy. It goes to
  all players near the NPC (`SynPacket`). No other caller.

**Client**

- `SeaTradeDecoder.DecodeItem` gives `SeaTradeItemChangedEvent(NpcId, List, Index, ItemId, Stock, Price)`. A page
  other than 0 or 1 is dropped with a log line.
- `WorldScene.ChangeSeaTradeItem` applies it only to the open sea trade of the same NPC (`SeaTradeSession.Change`),
  then `HudScreen.RefreshSeaTrade` shows the window again. An open count box takes the new stock and price, and its top
  count changes with them. It closes when the buy is no longer possible, for example at stock 0.

**Gaps**

- 807 for page 1 (the purchase list) changes the purchase price of the entry. The server sends only page 0.
- The client does not check that the item id of 807 is the item id of the entry. It takes the new item id.

---

## All trade data (808)

**Types**

- Reader: `TradePage` (the 805 layout) through `SeaTradeDecoder.DecodeAll`.

**Payload**

- The layout of 805 (`SC_TradeAllData`, `PacketCmd_SC.cpp:1406-1446`). The parameter is 0.

**Server**

- `SendAllGoodsData` (`MisSdk/NpcSdk.lua:1140-1149`) through `SendUpdateTradePage` (`:798-869`), to all players near
  the NPC. Its only caller is `UpdateGoodsData` (`MisSdk/ScriptSdk.lua:722-779`). That function resets the stock of
  each entry and takes a new random current price. It runs on the NPC triggers 51 and 52
  (`MisScript/NpcDefine.lua:314-320`).

**Client**

- `SeaTradeDecoder.DecodeAll` gives `SeaTradeItemsResetEvent(NpcId, Items)`. A trade type other than 2 is dropped
  with a log line.
- `WorldScene.ResetSeaTradeItems` applies it only to the open sea trade of the same NPC (`SeaTradeSession.Reset`).
  The open count box takes the new values, as for 807.

**Gaps**

- The parameter is read and dropped. The server sends 0.
- The pages of a page type other than 0 or 1 are read and dropped.

---

## Request trade (308) with the trade item sub-command (309): ship pick

**Types**

- Writer: `TradeBoatSelectRequest` (`Messages/Trade/TradeBoatSelectRequest.cs`) through `SelectTradeShipEncoder`
  for `SelectTradeShipCommand`.

**Payload**

- `u32` NPC world id, `u16` 309, `u8` `ROLE_TRADE_SELECT_BOAT` (4), `u8` ship index (the row of the trade list).
  Confirmed against the original client (`CS_SelectTradeBoat`, `PacketCmd_CS.cpp:376-386`).

**Server**

- The drops of `CharacterPrl.cpp:387-391` (trade, ship, stall, no talk control, locked bag, no item control). Then
  `MsgProc` (`MisSdk/NpcSdk.lua:1797-1800`) calls `TradeGoods`, which sends 805 (see above).

**Client**

- `WorldScene.ShowDockList` shows the trade list (type 0) in `LaunchListWindow`, also for one ship, with the title
  "Trade" and the action button "Trade". The player selects a row and clicks the button. `WorldScene.SelectDockShip`
  sends `SelectTradeShipCommand`, not `CMD_CM_BOAT_SELECT`.
- **The original client** acts on one click on a row (`CS_SelectBoatList`, `PacketCmd_CS.cpp:626-643`).

**Gaps**

- A bad ship index gets only a system notice, which shows as a toast. The trade list stays closed.

---

## Request trade (308) with the trade item sub-command (309): buy

**Types**

- Writer: `TradeGoodsBuyRequest` (`Messages/Trade/TradeGoodsBuyRequest.cs`) through `BuySeaTradeItemEncoder` for
  `BuySeaTradeItemCommand`.

**Payload**

- `u32` NPC world id, `u16` 309, `u8` `ROLE_TRADE_BUY_GOODS` (3), `u32` ship world id, `u8` page (always 0),
  `u8` index in the page, `u8` cargo slot, `u8` count. Confirmed against the original client (`CS_BuyGoods`,
  `PacketCmd_CS.cpp:402-416`) and the Lua handler (`MisSdk/NpcSdk.lua:1772-1794`).

**Server**

- `MsgProc` refuses a trade that is not of type `TRADE_GOODS` with a system notice and drops a count of 0.
- `BuyGoods` (`MisSdk/NpcSdk.lua:1048-1108`): a missing entry gives "BuyGoods:Function parameter error!". `BoatTrade`
  checks the dock. Stock 0 gives the bicker notice "Item is sold out. Please wait!". An entry with a level above 0
  needs a Commerce Permit: no permit gives a system notice, a lower level gives the bicker notice "Required N Lv
  Commerce Permit to buy this product!". A count above the stock becomes the stock.
- `CCharacter::SafeBuyGoods` (`Character.cpp:3121`) refuses with a notice: a ship that is not docked at this dock, an
  unknown item, a locked bag, a book being read, a count above the stack limit (bicker notice), a cargo slot past the
  capacity, a cargo slot that holds the same item that does not stack, or too little gold. It pushes the items to the
  first stacks and free places of the cargo (`defKITBAG_DEFPUSH_POS`), not to the cargo slot. With a full cargo it
  buys as many as fit, or sends "inventory is full". It takes the gold, sends the cargo sync and the gold sync, then
  807.

**Client**

- **Drag of a sea trade item onto a cargo slot:** `SeaTradeWindow` emits `ItemDropped` with that slot. A drop on
  the cargo area outside a cell gives no slot. `HudScreen.OpenSeaTradeBuy` calls `SeaTradeSession.PrepareBuy` and
  opens `NpcShopTradeBox` with the stock line. The top count is the lowest of gold ÷ price, the stock, the room in
  the cargo, the stack limit and 255. An item that does not stack has count 1 and a confirm only.
- **Right-click on a sea trade item:** buys one into the first stack of the same item, else into the first free
  cargo slot (`ShipCargo.FindSlotFor`), with no box.
- **Buy or Enter in the box:** `HudScreen` emits `SeaTradeBuyRequested`, and `WorldScene.BuySeaTradeItem` sends
  `BuySeaTradeItemCommand(NpcId, ShipId, Index, CargoSlot, Count)`.
- **Refusals before the send**, each with a toast and no packet: stock 0 ("This item is sold out"), a level above the
  permit ("Your Commerce Permit level is too low"), less gold than one item ("Not enough gold"), no room in the cargo
  ("The cargo is full").

**Gaps**

- The client does not check the dock of the ship. The trade list holds only ships of that dock.

---

## Request trade (308) with the trade item sub-command (309): sale

**Types**

- Writer: `TradeGoodsSaleRequest` (`Messages/Trade/TradeGoodsSaleRequest.cs`) through `SellCargoItemEncoder` for
  `SellCargoItemCommand`.

**Payload**

- `u32` NPC world id, `u16` 309, `u8` `ROLE_TRADE_SALE_GOODS` (2), `u32` ship world id, `u8` cargo slot, `u8`
  count. Confirmed against the original client (`CS_SaleGoods`, `PacketCmd_CS.cpp:388-400`) and the Lua handler
  (`MisSdk/NpcSdk.lua:1757-1771`).

**Server**

- `SaleGoods` (`MisSdk/NpcSdk.lua:989-1046`): `BoatTrade` checks the dock, `GetSaleGoodsItem` finds the item of the
  cargo slot. The price is the current price of the item on the purchase list, else 0. The sale tax per item is
  `floor(price * ((max(0, 30 - sqrt(cess)) + cess^-0.5) / 100) + 0.5)`, with cess 1 when the player has no Commerce
  Permit or a permit with 0 points. `SafeSaleGoods` gets the price minus the tax. After the sale the notice "Deduct
  Tax. Total:(X G). Unit:(Y G)" follows.
- `CCharacter::SafeSaleGoods` (`Character.cpp:2983-3119`) refuses with a notice: a ship that is not docked here, a
  locked bag, a trade, a stall, a book being read, a bad cargo slot, an unknown item, a quest item, an empty slot or
  a count above the stack. It pops the count, pays `price * count` and sends the cargo sync, the gold sync and the
  notice "You sold N X and got (M) money".
- **A cargo item that is not on the purchase list** (source only, no live check): the price is 0, so the tax is 0
  and `SafeSaleGoods` gets 0. With 0 it pays half the item table price (`(lPrice >> 1)`, `Character.cpp:3093`), as
  the NPC shop sale does. The tax notice says "Total:(0G). Unit:(0G)".

**Client**

- **Drag of a cargo item up onto the sea trade items, or a right-click on a cargo item:** `SeaTradeWindow` emits
  `CargoItemSaleRequested`. `HudScreen.OpenCargoSale` calls `SeaTradeSession.PrepareSale` and opens the box with the
  full stack, the price per item after the sale tax (`SaleTax.PerItem`, the server formula) and the sale tax line of
  the count. The server notice stays the final result.
- **A cargo item that the NPC does not buy:** the toast "This NPC does not buy this item" and no packet.
- **Sell or Enter in the box:** `HudScreen` emits `SeaTradeSellRequested`, and `WorldScene.SellCargoItem` sends
  `SellCargoItemCommand(NpcId, ShipId, CargoSlot, Count)`.

**Gaps**

- The client does not send the sale of a cargo item that the NPC does not buy, so it does not get the half price that
  the server pays for it.
- The count byte limits a sale to 255 items.
