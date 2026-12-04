# Legacy protocol packets

This folder records every packet that `src/Top.Legacy.Protocol` reads or writes. For each packet it gives:

- the direction, the opcode and our reader or writer type
- the payload, with each variant
- each situation in which the original server sends the packet, or how the server reacts to it
- how our client handles each situation
- the gaps: what the server can send that we do not read or do not handle

| File | Packets |
|---|---|
| [session.md](session.md) | ServerPublicKey 943, PrivateKey 355, Ping 515/15, CheckPing 537/17, GroupPing 5022/6022, Login 431/931, Logout 432, DeleteCharacter 436/936, CreateSecondPassword 346/941, ChangeSecondPassword 347/942, BeginPlay 433/933, EndPlay 434/934 |
| [view.md](view.md) | EnterMap 516, CharacterBeginSee 504, CharacterEndSee 505, SideInfo 542, ItemBeginSee 506, ItemEndSee 507, and the blocks they embed |
| [actions.md](actions.md) | NotiAction 508 (all action types), BeginAction 6 (with SKILL 2, EVENT 18 and STOP_STATE 20), EntityEvent 345, EndAction 7, FailedAction 520, PreMoveTime 536 |
| [attributes.md](attributes.md) | AttributeSync 509, AttributeReassign 8 |
| [skills.md](skills.md) | SkillBagSync 510, SkillUpgrade 11 |
| [skill-states.md](skill-states.md) | SkillStateSync 511, AddItemCha 532, the state blocks of EnterMap, BeginSee, SKILL_SRC and SKILL_TAR, the state list of the client, the area states AStateBeginSee 522 and AStateEndSee 523 |
| [respawn.md](respawn.md) | QueryRelive 535, DieReturn 10, the death window |
| [ships.md](ships.md) | BoatCreateInfo 838, BoatPartUpdate 339, BoatUpdateInfo 839, BoatCreate 338, BoatCancel 340, Ship add 843 (not sent), BerthList 841, BoatLaunch 341, BoatSelect 343, BoatInfoRequest 344, BoatInfo 845 |
| [items.md](items.md) | TemporaryKitbagSync 35/554, KitbagLock 31, KitbagUnlock 32, lock state 553 |
| [chat.md](chat.md) | Say 1, Local message 501, Channel say 6401/6402/6404/6405, Private say 6403, Party message 5404, Private message 5403, Guild 5405, World 5402 and Trade 5401 messages, SystemInfo 517, ScreenNotice 860, GuildNotice 5417, Broadcast 5400, ScrollText 5411, PopupNotice 568 |
| [guild.md](guild.md) | GuildInfo 913, guild member list 5030, guild member permission 5031, guild applicant list request 404, guild applicant list 904, guild create ask 901, guild create answer 401, guild list 902, guild apply 402, guild apply confirm ask 903, guild apply confirm answer 403, guild approve 405, guild reject 406, guild kick 407, guild leave 408, guild disband 409, guild motto 410, guild permission 413, guild leave notice 911, guild kick notice 912, guild challenge list 905, guild challenge 411, guild rank claim 412 |
| [friends.md](friends.md) | GmInfo 5032 |
| [party.md](party.md) | PartyInvite 5001, PartyRefresh 5002, PartyInviteCancel 5003, PartyInviteRequest 6001, PartyAccept 6002, PartyRefuse 6003, PartyLeave 6004, PartyKick 6005, PartyMemberVitals 519, PartyLeaderNotice 524, TeamFightAsk 21, TeamFightAskNotice 543, TeamFightAnswer 22 |
| [npc-dialog.md](npc-dialog.md) | RequestTalk 301 with TalkPage 302 and FunctionItem 303, TalkPage 801, FunctionPage 802, CloseTalk 803 |
| [npc-shop.md](npc-shop.md) | TradePage 805, RequestTrade 308 with TradeItem 309 (buy and sale) |
| [repair.md](repair.md) | BeginItemRepair 546, ItemRepairAsk 23, ItemRepairAskNotice 544, ItemRepairAnswer 24 |
| [forge.md](forge.md) | BeginItemUpgrade 834, BeginItemForge 835, BeginItemUnite 836, BeginItemMilling 837, BeginItemPurify 849, BeginGetStone 872, ItemForgeAsk 25, ItemForgeAskNotice 548, ItemForgeAnswer 26, ItemForgeAnswerNotice 549 |
| [sea-trade.md](sea-trade.md) | TradePage 805 of trade type 2, TradeData 807, TradeAllData 808, RequestTrade 308 with TradeItem 309 (ship pick, goods buy and goods sale) |
| [player-trade.md](player-trade.md) | CharacterTradeRequest 312, CharacterTradeAccept 313, CharacterTradeCancel 315, CharacterTradeItem 316, CharacterTradeValidateData 317, CharacterTradeValidate 318, CharacterTradeMoney 319, CharacterTrade 811 with the sub-commands Request 812, Cancel 813, Item 814, Page 815, ValidateData 816, Validate 817, Result 818 and Money 819 |
| [black-market.md](black-market.md) | BlackMarketExchangeData 571, ExchangeData 575, BlackMarketExchangeUpdate 573, BlackMarketExchangeAnswer 572, RequestTrade 308 with BlackMarketExchangeReq 51 |
| [quests.md](quests.md) | RequestTalk 301 with Mission 322, MissionPage 827, MissionLog 325/828, MissionLogInfo 326/829, MissionLogClear 327/831, MissionLogChange 830, MissionLogAdd 832, TriggerAction 826, NpcStateChange 825 |
| [rates.md](rates.md) | RequestDropRate 356/623, RequestExperienceRate 357/624 |
| [opcodes.md](opcodes.md) | Inventory of all 383 opcodes: server status, original client status, our status, feature group |

The research was done on 2026-09-27 against `sources/` of the reference repo and the working tree of
`prototype/godot`. Line numbers change when the code changes. Use them as a start point, not as a fact.

## Conventions

- File paths are relative to the root of the reference repo (see `CLAUDE.md`).
- `sources/` is one server build. Other servers on the same protocol can differ. See "Porting" in
  `docs/agents/standards.md`.
- A bare server file name is under `sources/Server/GameServer/src/`. `ToClient.cpp` and `ToGameServer.cpp` are
  under `sources/Server/GateServer/src/`. `GroupServerAppServ.cpp` is under
  `sources/Server/GroupServer/src/`. `AccountServer2.cpp` is under `sources/Server/AccountServer/src/`.
- `PacketCmd_SC.cpp`, `NetProtocol.cpp`, `NetIF.cpp`, `ProCirculateCS.cpp`, `HMAttack.cpp` and `STMove.cpp` are the
  original client, under `sources/Client/src/`.
- `CompCommand.h`, `NetCommand.h`, `NetRetCode.h` and `ChaAttrType.h` are under
  `sources/Libraries/common/include/`.
- "Self" means `CCharacter::ReflectINFof` (`Character.cpp:484-497`): the packet goes to the owning player only.
- "Eyeshot" means `Entity::NotiChgToEyeshot(pk, bIncludeOwn)` (`Entity.cpp:176`): the packet goes to all players in
  view. The owner is included unless the call passes `false`.
- Positions in a packet are in centimetres. The bridge converts them to metres.

## How a packet reaches the client

1. `GateConnection.ReadPackets` (`src/Top.Legacy.Protocol/Transport/GateConnection.cs:209-250`) answers the ping
   opcodes 515, 537 and 5022 itself. It gives every other opcode to the listener.
2. `GateListener.OnReceived` (`src/Top.Client.LegacyBridge/GateListener.cs:36-55`) finds the decoder that
   `ServerConnection.Messages.cs` registered for the opcode.
   - No decoder: `Log.Info("packet N was received and has no decoder")`, and the packet is dropped.
   - The decoder returns `null`: `Log.Info("... carries nothing the client decodes")`, and the packet is dropped.
   - The reader throws (for example `InvalidDataException` at the packet end): `GateConnection.Deliver`
     (`GateConnection.cs:300-310`) logs `Log.Error` and drops the packet.
3. The event goes into a queue. `ServerConnection.Drain` gives it to the handlers that `Subscribe<TEvent>` added. An
   event with no handler is dropped with no log (`ServerConnection.cs:183`).

A packet goes out through `ServerConnection.Send` (`ServerConnection.cs:117-137`), which finds the encoder for the
command type. `GateConnection.WriteToGate` (`GateConnection.cs:330-352`) writes the opcode, the packet counter (the
gate WPE check, `ToClient.cpp:307-319`) and the payload.

## Most important findings

These are defects or missing behaviour with a visible effect. The files give the details.

| # | Finding | File |
|---|---|---|
| 1 | Map switch, teleport, relive and the GM transform send EnterMap again while the player is in the world. `WorldScene.SwitchMap` handles each one, also on a ship: the ship that the EnterMap names is the main character again. | [view.md](view.md#entermap-516) |
| 2 | Launch, dock and a login at sea move the control between the player's character and the own ship. At a login at sea the server sends no BeginSee of the own ship. The ship has a new world id at each login. The client makes the ship from the EnterMap ship list. | [view.md](view.md#entermap-516) |
| 3 | A LOOK NotiAction with sync type CHANGE has 2 bytes for an unchanged slot, not 8. The server sends it after every hit and skill cast. The original client reads 8 and gets wrong values. Our reader reads 2 (fixed 2026-10-19, pinned on a live capture). | [actions.md](actions.md#look-5) |
| 4 | Normal combat HP changes come in NotiAction SKILL_TAR. We read it for HP and death of the target and the source. The target skill states go to the state list of the character at the hit trigger, but nothing shows them yet, and we show no damage numbers. Only the attacks of the main character play hit effects. | [actions.md](actions.md#skill_tar-4) |
| 5 | The group server always refuses a security code change with 534, because of a stray `;` (`GroupServerAppServ.cpp:2058-2060`). | [session.md](session.md#changesecondpassword-347--reply-942) |
| 6 | When the client is in the wrong state, the gate answers Create and Change security code with a DeleteCharacterReply 936 code 2. We drop it, and the form waits and does not stop. | [session.md](session.md#deletecharacter-436--deletecharacterreply-936) |
| 7 | A database error can make the group server write a character list that our reader cannot read. There is no reply timeout, so the login screen or the world waits and does not stop. | [session.md](session.md#login-431--loginreply-931) |
| 8 | Kitbag readers find a ship item with a fixed id list `{ 3988 }`. The server uses item type 43. | [view.md](view.md#itemgrid-as-kitbag-content) |
| 9 | AttributeSync: we map 14 of 74 attribute ids and ignore the sync type. AP, fame and all combat stats make no event. | [attributes.md](attributes.md) |
| 10 | Known issue, kept by user decision: the server's temporary bag has 32 slots. The client holds and shows 16, as the inventory spec says. An item in slot 16 or higher is dropped with a warning and the player cannot see it. | [items.md](items.md#temporarykitbagsync-35--reply-554) |
| 11 | `MakeItem` reports a full bag as item-failed code -4, a kitbag code (`Character.cpp:3346`). The original client shows "Unknown item usage failure code". We map -4 to bag full. | [actions.md](actions.md#item_failed-15) |
| 12 | An equip names no link: the server fills the first free fitting link, or with target -2 the second ring or sword link. The client rings only the equip slots the server can fill, so a bracelet always goes to bracelet 1 when both are empty or both full. | [actions.md](actions.md#item_use-11) |
| 13 | The server refuses every unequip with bag full while the bag has no free slot, with a notice that asks for 5 free slots (`CharacterCmd.cpp:1076-1080`). An unequip onto a filled bag slot does not swap: the item goes to the first free slot. | [actions.md](actions.md#item_unfix-10) |
| 14 | A take from the temporary bag reports every failure after the pop as bag full, also a trade or stall lock of the bag. Take all against a full bag gives one bag-full notice for each item it cannot place. | [actions.md](actions.md#kitbagtmp_drag-29) |
| 15 | A delete has no count: the server always destroys the whole stack. The confirmation names the count. | [actions.md](actions.md#item_delete-13) |
| 16 | The server lets a ship deed be thrown and deleted; the thrown deed takes the ship off the character, and a pick-up resets the ship to level 1 with 0 experience. Our item table has no flags for ship types, so the client disables both. | [actions.md](actions.md#item_throw-9) |
| 17 | The server has one 200 ms throttle for consumable use, shared by all players (`CharacterCmd.cpp:929-934`). A use inside it gets no reply: nothing is used and no failure comes. A script refusal comes as a system notice with the reason, which shows in the System channel of the chat panel, then ITEM_FAILED UNUSE, which shows the toast "Can't use this item". A teleport scroll is used up but the client stays on the old map (finding 1). | [actions.md](actions.md#item_use-11) |
| 18 | The group server tells the inviter why a party invite was refused only with a system message 517, which shows only in the System channel of the chat panel. The party state does not change, and a leave or a kick that the server ignores gets no reply at all. | [party.md](party.md#party-invite-request-6001--leave-6004--kick-6005) |
| 19 | The game server drops a chat line, a GM command too, that comes less than its `say_interval` (1 s in the shipped config) after the last line. It tells the sender only with a system message 517, which shows in the System channel of the chat panel. | [chat.md](chat.md#say-1) |
| 20 | The Lua `FuncPage` sends a function page with no text (`SendFuncPage`, `MisSdk/NpcSdk.lua:196-212`). The reader reads the option count as the text length and drops the packet or shows wrong text, as the original client does. The request talk gets no answer when the player trades, sails, has a stall or a locked bag: the dialog does not open and the client shows nothing. | [npc-dialog.md](npc-dialog.md#function-page-802) |
| 21 | The server writes the failure of a quest (830) with one more byte, the log index, before the quest id (`Mission.cpp:1801`). The original client reads wrong values. Our reader skips the byte when the packet has 4 bytes. | [quests.md](quests.md#quest-log-change-830) |
| 22 | The quest packets have no request id. A quest page (827) shows only in an open dialog of the same NPC. After Accept or Complete the client asks for the first page of the NPC at once, because a quest with more steps sends no quest log packet at the first NPC. A server notice during an option wait ends the wait, also a notice that has no relation to the option. | [quests.md](quests.md#request-talk-301-with-the-mission-sub-command-322) |
| 23 | Ground items with no scene event (loot, thrown items) show with their name and can be picked up. Pick-all measures the 7 m from the predicted position, so a pick-all during a walk can get "too far". Portals and other scene events show as a placeholder ring. Only the players in view at the spawn get the real appear type: a later see is natural. | [view.md](view.md#itembeginsee-506) |
| 24 | The GM kill `Hp_Endure_Dmg` only sets HP. The server does not call `SetDie` and no hit comes. An AttributeSync with HP 0 opens the death window (as in the original client), but a die return has no effect until the next log in. Kill the player with a monster to check the death flow. | [respawn.md](respawn.md#gaps) |
| 25 | A ship that sinks with no hit (no fuel) gets a ScreenNotice and an AttributeSync with HP below 0, and nothing more: no hit and no CHANGE_CHA. The client opens the death window from the AttributeSync, as the original does (`HMAttack.cpp:500-503`), and the town button sends the die return. No live check yet. | [respawn.md](respawn.md#gaps) |
| 26 | In a fight the server ignores a Rest sit with no relay and no error (`CharacterPrl.cpp:2521-2522`). The client does not know the fight state, so it shows its own character seated while the server and other players see it stand. | [actions.md](actions.md#face-19-and-skill_pose-21) |
| 27 | BoatInfo 845 holds the table values of the ship and its parts, not the live attributes of the ship, and the current endure and supply are written equal to the max values. The original window shows the live attributes of the ship. Our ship info window shows the table values from 845 for attack, defence, range, firing speed, speed and capacity, and takes durability, fuel, level and experience from the ship state. | [ships.md](ships.md#boatinfo-845) |
| 28 | `WriteSkillbag` stops early when a skill grid or its level data is missing (`CharacterPacket.cpp:148-153`). The skill count is then wrong: EnterMap and SkillBagSync 510 fail to read, and the client loses the map entry or the new default skill. | [skills.md](skills.md#skillbagsync-510) |
| 29 | The switch BeginSee 504 of a launched ship can carry a dead exist state, for example for a ship that sank and was salvaged. The original client ignores the exist state of a ship that becomes the main character (`NetProtocol.cpp:603`). The client sets a switched ship to alive: a dead state would block all movement of the ship. | [ships.md](ships.md#boatlaunch-341) |
| 30 | The server gives no answer packet to a skill upgrade (11). A refused upgrade gets only a system notice (no skill, not enough skill points), or nothing when the job, the level or the required skills do not permit it (`CanLearnSkill`). The client sees only that no SkillBagSync MODI comes. | [skills.md](skills.md#skillupgrade-11) |
| 31 | The server sends no packet for a new ship: the writer of `CMD_MC_BOAT_ADD` 843 has no caller, and a build sends only the bag. A ship built after the map entry has no own ship data until the next map entry, so its launch list row shows the Vessel Deed icon. | [ships.md](ships.md#ship-add-843) |
| 32 | The original client sends a cancel 340 at every hide of the build window. When a new 838 comes while the window is open, that cancel frees the new construction, and each part change after it gets the notice "You have not build a boat". The client sends 340 only for Cancel, close, Escape and a main character change. | [ships.md](ships.md#boatcancel-340) |
| 33 | The "Trade" option of a shop NPC sends a trade page (805) of trade type 1 (`TRADE_BUY`), not 0. The server sends no result of a buy or a sale (806 and 809 have no sender): the bag sync, the gold sync and a system notice are the result, and a refusal is only a system notice. The server ignores the bag slot of a buy and pushes the items to the first stacks and free slots. | [npc-shop.md](npc-shop.md#trade-page-805) |
| 34 | The eyeshot SKILL_SRC writer writes the count of the changed states and then all states (`FightAble.cpp:648-665`, the change check is commented out). The original client replaces its state list with the first pairs, so states go away for up to 1 s, or reads missing bytes as 0. The client only adds and changes states from SKILL_SRC, and reads a missing byte as 0. | [skill-states.md](skill-states.md#the-state-blocks-of-skill_src-and-skill_tar) |
| 35 | The original client puts an area state effect 0.5 m from the corner of its 2 m cell, adds the effects of each new list over the old ones, and removes effects only when a cell has no state left. The client shows one effect for each different effect id at the cell centre and replaces the cell effects at each list. | [skill-states.md](skill-states.md#area-states-astatebeginsee-522-and-astateendsee-523) |
| 36 | No packet ends a fight invite. A Decline and the time-out come only as system notices 517 ("<name>Cancel PK request", "Invite time out!"). The fight invite window counts its own 30 s, and the window of the inviter stays open after a Decline of another player. The packet has no fight kind, so an invited player sees Duel for a party fight where each side has one row. | [party.md](party.md#team-fight-ask-notice-543) |
| 37 | The server gives no answer packet to a refused stat point spend (8), only a system notice. Two quick clicks of "+" with 1 stat point give the notice for the second click, as in the original. The server also reads one pair more than the count (`CharacterCmd.cpp:2042`), and the read past the end gives 0, so a packet with exactly the count of pairs works. | [attributes.md](attributes.md#attributereassign-8) |
| 38 | A sea trade sale of a cargo item that is not on the purchase list of the NPC has price 0, so the server takes no sale tax and pays half the item table price (`SafeSaleGoods`, `Character.cpp:3093`). The client dims such an item and does not send its sale. The server sends 807 only after a buy, and 808 only from a timer, to all players near the NPC. | [sea-trade.md](sea-trade.md#request-trade-308-with-the-trade-item-sub-command-309-sale) |
| 39 | A black market exchange that is not on the `ChangeItemList` whitelist gets a system notice and no answer (572). A locked bag or a bag with no free slot also gets only a notice. With `Addons/npcexploit.lua`, a request after another NPC page is dropped with no notice. | [black-market.md](black-market.md#request-trade-308-with-the-black-market-exchange-sub-command-51) |
| 40 | The server sends no trigger action (826) when a quest item goes out of the bag. It sets the count to the bag count with no packet, and only the next quest details (829) show it. The client asks for 829 after a bag change that makes the bag count lower than the shown count. | [quests.md](quests.md#quest-log-request-325-quest-details-request-326-abandon-request-327) |
| 41 | The original client can click a coordinate only in the Quest window, and only when the whole color run is `place(x,y)`. The line wrap makes this work on some plain-text coordinates and not on others, and a place name in the parentheses stops the client. The client makes a link of each coordinate pair in the quest texts, the text objectives and the NPC talk text. | [quests.md](quests.md#quest-text-markup-and-links) |
| 42 | The server does not count a failed quest as in the log: its NPC offers it as a new quest, and Accept adds a second entry with the same id. The failure notice of a turn-in comes only from a delivery page sent before the failure. After an abandon the NPC keeps its old quest mark until the next first page. | [quests.md](quests.md#request-talk-301-with-the-mission-sub-command-322) |
| 43 | The gate drops a Local message that holds `#21`, with no message (`ToClient.cpp:506-509`). The client and the CLI send each `#21` as `#99` and read each `#99` of a Local message as `#21`, as the original client does. So a player cannot send the text `#99` on Local. | [chat.md](chat.md#say-1) |
| 44 | The scripts of the reference server replace the Lua `PopupNotice` with a function that sends opcode 503 (`CMD_MC_MAPCRASH`), not 568 (`initial.lua:207-215`). Each Lua popup notice, for example "Inventory is locked.", comes as 503. The client decodes only 568, so these notices do not show. | [chat.md](chat.md#popup-notice-568) |
| 45 | A World message of a player who is not a GM costs gold: 1000, and 1000 more for each World message less than 3 minutes after the last one, to 100000 (`GroupServerAppChat.cpp:180-189`). The game server takes it with no question and tells the fee only with a system message 517. The client shows no cost before the send. The group server also refuses a second World message in 60 s and a second Trade message in 300 s with "Do not spam!" (`GroupServer.cfg:40-41`). Trade costs no gold in this build. | [chat.md](chat.md#channel-say-6401-6402-6404-6405) |
| 46 | The group server drops a private message to a name of more than 16 bytes with no message (`GroupServerAppChat.cpp:377`). The client stops a name of more than 16 characters, but a name of 16 characters or less with 2-byte characters can be more than 16 bytes. The PM does not arrive and the player sees nothing. | [chat.md](chat.md#private-say-6403) |
| 47 | The group server refuses a private message to a player who is not online, to the own name or to a player who refuses private messages only with a system message 517 (`GroupServerAppChat.cpp:382-400`). The client makes no PM tab for a refused message. The refusal shows on the System tab and on the All tab, not on the PM tab of that player. | [chat.md](chat.md#private-say-6403) |
| 48 | The item forge result (549) has two body forms with no marker: a 6-byte result for self and the players near, and a 2-byte rejection for self. The original client reads the rejection as character id 0. The reader tells them apart by the body length. An Effectiveness failure comes as the 2-byte rejection, not as result 2, so no failure effect plays and the window stays open. | [forge.md](forge.md#item-forge-result-549) |
| 49 | Gem Extraction with the pliers of a socket that has no gem takes the gold, gives nothing and reports success. The client keeps Extract off in that case, and when the bag has no free slot. Equipment Upgrade has no free bag slot check on the server. | [forge.md](forge.md#item-forge-result-549) |
| 50 | The server keeps the forge NPC after each rejection, so it accepts a new ask with no new begin command. The Blacksmith window stays open after a rejection. Combine has no cost packet: the server takes 5000 gold and answers the ask itself. | [forge.md](forge.md#item-forge-ask-25) |
| 51 | The server starts a player trade on any accept (313) with the world id of a player near: it keeps no request, so a player who asked for nothing, and a player below level 6, can be put in a trade. The trade card of the client goes after 30 s; the original request box has no time limit. A map switch to another map and a logout end the trade with a cancel (813) to the other player only, so the client ends the trade itself on a map change. | [player-trade.md](player-trade.md#character-trade-accept-313) |
| 52 | The server sends the lock (816) and the confirm (817) of a trade only to the other player, so the client shows the own lock and confirm at once, and keeps the own lock also when the server refuses it. The bag sync of a trade comes before the result (818), so the bag slot warning of the result can show after a trade that put all items in the bag, as in the original client. The client has no IMP in the trade: it drops the IMP amount (819) and does not read the IMP update 611. | [player-trade.md](player-trade.md#trade-result-811818) |
| 53 | After a 903 question the server keeps a flag until the 403 answer. While the flag is set, an apply to a different guild gives no packet and no message. The client answers no when the question closes with no answer. | [guild.md](guild.md#guild-apply-confirm-answer-403) |
| 54 | The server does not check the Manage bit of a permission change (413): the check is `!emGldPermMgr&guildPermission`, which is always 0. Each member can change the permission of each member but the leader. The client shows Permissions only with the Manage bit. | [guild.md](guild.md#guild-permission-413) |
| 55 | The handler of 413 has no `break` and continues into the handler of 401. It sends no message, but it clears the create flag of the NPC, so a create dialog that is open at that time makes no guild. | [guild.md](guild.md#guild-permission-413) |
| 56 | The server refuses a motto (410) or a disband password (409) that fails its text check with no message. The client checks the text before the send and shows the fault. | [guild.md](guild.md#guild-motto-410) |
| 57 | No script ends a guild war bid. A bid takes the gold, and the rank and the bid stay. A rank whose challenger guild is not found comes in 905 as an empty rank, so a bid on it goes out as 412 and the server refuses it. | [guild.md](guild.md#guild-challenge-list-905) |
