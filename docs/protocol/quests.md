# Quest packets

See [README.md](README.md) for the file path conventions. `Messages/` is short for
`src/OpenPKO.Legacy.Protocol/Messages/`, and `MissionSdk.lua` and `NpcSdk.lua` are under
`server/GameServer/resource/script/MisSdk/`.

## Summary

- This file covers the quest page of the NPC dialog (301 with the mission sub-command 322, and 827), the quest log
  (325, 326, 327 and 828 to 832), the quest progress (826) and the quest mark of an NPC (825).
- The client uses the term "quest" (`GLOSSARY.md`). The protocol layer keeps the legacy name "mission".
- The readers and the writers are pinned on bytes built by hand from the C++ source and the Lua scripts. Only the
  825 reader is pinned on a capture from the server.
- The legacy client has no quest tracking panel. `QuestCard` is new port UI from the design canvas. The HUD shows a
  `QuestCard` only for a pinned quest, at most 3 (`QuestPins.MaximumCount`). All quests are in the Quest window.
- **Pins:** Pin and Unpin in the footer of the Quest window pin the selected quest (Pin is off when 3 quests are
  pinned), and a pinned quest shows a pin mark on its row. The footer check box "Auto-pin new quests" (on by default)
  pins each quest that the player accepts while a place is free; with 3 pinned quests the new quest goes only to the
  Quest window. With auto-pin on, a pinned quest that leaves the log gives its place to the newest quest that is not
  pinned. The cards show the pins in the order of the pins. A click on the card of a complete or failed quest (its body
  is folded) opens the Quest window on that quest. `ClientSettings` keeps the check box for each server address and
  the pins for each server address and character name, on this PC.
- The last section, [Quest text markup and links](#quest-text-markup-and-links), describes the markup of the quest
  texts and the coordinate links.
- Not in scope, because they do nothing in the legacy game: 822 (`CMD_MC_MISSION`, the client handler is commented
  out, `NetProtocol.cpp:1589-1592`), 824 (`CMD_MC_MISSIONTALK`, no sender), `CS_MissionTalk` (no caller) and
  `CS_SelMissionFunc` (its only caller, `_byTalkStyle == 2`, never runs).

---

## Request talk (301) with the mission sub-command (322)

**Types**

- Writers: `MissionSelectRequest` (`Messages/Mission/MissionSelectRequest.cs`) through `SelectNpcDialogQuestEncoder`,
  and `MissionPageRequest` (`Messages/Mission/MissionPageRequest.cs`) through `AcceptQuestEncoder` and
  `CompleteQuestEncoder` (`src/OpenPKO.Client.LegacyBridge/NpcDialog/`).

**Payload**

- `u32` NPC world id, `u16` sub-command `CMD_CM_MISSION` (322), `u8` command, then:
  - Command 4 (`ROLE_MIS_SEL`): `u8` quest index. Confirmed against `CS_SelMission` (`PacketCmd_CS.cpp:537-547`).
  - Command 6 (`ROLE_MIS_BTNACCEPT`) or 7 (`ROLE_MIS_BTNDELIVERY`): `u8` selected reward index, `u8` parameter.
    Confirmed against `CS_MissionPage` (`PacketCmd_CS.cpp:524-535`). The legacy client sends parameter 0 (the default
    argument of `CS_MissionPage`, `UIMissionForm.cpp:107`).
- The quest index is the position of the quest in the quest list of the last function page (802), not the position
  in the sorted list that the dialog shows. `GetMissionInfo` (`MissionSdk.lua:1668`) finds the quest by this index.

**Server**

- `MsgProc` (`NpcSdk.lua:1804-1805`) gives the packet to `MissionProc` (`MissionSdk.lua:1778-1802`):
  - Command 4: `SelMissionList` (`MissionSdk.lua:1666`) keeps the quest as the temporary quest of the NPC
    (`SetMissionTempInfo`) and sends a quest page (827): `SendAcceptPage` for a new quest, `SendDeliveryPage` for a
    ready quest, `SendPendingPage` for a quest in progress. A random quest that the player does not have yet is
    accepted at once and gets a pending page (`:1699-1750`). A full quest log for a random quest gives a system
    message (517, `:1704-1709`).
  - Command 6: `IsMissionFull` (10 quests, `ROLE_MAXNUM_MISSION`, `RoleCommon.h:43`) gives the notice "Quest slots
    are all taken. accept quest failed!" (860, `:1789-1791`). Else `AcceptMission` (`:1324`): a bag with fewer empty
    slots than `begin.baggrid` gives "Inventory space insufficient, requires N space. Activation of quest failed!"
    (860, `:1367-1378`). Else the start trigger adds the quest to the log (832) and the NPC state is refreshed.
  - Command 7: `CompleteMission` (`:1450`) reads the reward index and the parameter. A failed quest gives
    "Quest[name]has failed, please select to abandon to clear quest log!" (860, `:1481-1485`). A bag with fewer
    empty slots than `result.baggrid` gives "Inventory space insufficient, requires N1 slot. Completion of quest
    failed!" (860, `:1489-1500`). Else the result trigger runs (it usually removes the quest from the log, 831) and
    `MisPrizeProc` (`:2190`) gives the rewards: in the select-one mode only the reward at the index, in the select-all
    mode all rewards.
  - A failed quest: `MisHasRole` (`Mission.cpp:1724-1735`) is false for it, so `MissionState`
    (`MissionSdk.lua:2330-2395`) never gives it the delivery state. When its start conditions pass, the NPC lists it as
    a new quest, and Accept adds it to the log a second time (832 with the same id). The failure notice of command 7
    comes only from a delivery page that the NPC sent before the quest failed.
  - Another command gives a system message "MissionProc:incorrect quest page command type!".
- Failures of the scripts (no quest data, a bad index) give system messages (517).

**Client**

- **Click on a quest row, or Enter on the focused quest row:** `NpcDialogWindow` emits `QuestSelected` or
  `FocusedRowSelectRequested`. `NpcDialog.SelectQuest` gives `SelectNpcDialogQuestCommand(NpcId, QuestIndex)` with
  the index from the function page, and disables the rows until the answer.
- **Accept or Complete, or Enter on a quest page with no focused button:** `NpcDialog.Accept` gives
  `AcceptQuestCommand(NpcId)` (reward 0, parameter 0). `NpcDialog.Complete` gives `CompleteQuestCommand(NpcId,
  RewardIndex)` (the selected reward, or 0, parameter 0). With it, the step gives `OpenNpcDialogCommand(NpcId)`:
  `WorldScene` sends a request for the first page of the NPC (301 with 302, page 0) at once after the action. Both
  buttons stay disabled until that page comes.
- **The answer:** the server handles the two packets in order, so the result of the action comes first: a system
  message ([chat.md](chat.md#system-message-517)) or a screen notice ([chat.md](chat.md#screen-notice-860)), for
  example a full quest log or a full bag, and a quest log change (830, 831 or 832) changes the log. Then the function
  page (802) shows the new quest states. A server notice does not end the wait of a quest action, because the page
  follows. A quest with more than one step (for example "Blacksmith's Greetings", delivered to Goldie, then to Senna)
  sends no quest log packet at the first NPC; the page still shows that the NPC has no more rows for it. No page in 3 s closes the dialog, as for an option.
- **The original client** closes the quest form after each click (`UIMissionForm.cpp:106`) and shows nothing until
  the next page.

**Gaps**

- The parameter byte is always 0. `CompleteMission` gives it to `MisPrizeProc`, which does not read it in this build.

---

## Quest page (827)

**Types**

- Reader: `MissionPage`, `MissionContent`, `MissionNeed`, `MissionPrize` (`Messages/Mission/`) through
  `QuestPageDecoder` (`src/OpenPKO.Client.LegacyBridge/NpcDialog/QuestPageDecoder.cs`).

**Payload**

- `u8` command, `u32` NPC world id, `string` quest name. Command 6 (`ROLE_MIS_BTNACCEPT`), 7 (`ROLE_MIS_BTNDELIVERY`) or
  8 (`ROLE_MIS_BTNPENDING`). Then the content:
  - `u8` need count. For each need a `u8` kind: item (0, `MIS_NEED_ITEM`) and kill (1, `MIS_NEED_KILL`) give `u16` id,
    `u16` count, `u8` current count. Text (5, `MIS_NEED_DESP`) gives a `string`.
  - `u8` reward mode: 0 select one (`PRIZE_SELONE`), 1 all (`PRZIE_SELALL`).
  - `u8` reward count. For each reward `u8` kind, `u16` value 1, `u16` value 2. Kinds: item (0, item id and count),
    money (1, amount), fame (2, amount), trade tax (3, `RoleCommon.h:189-192`), fairy experience (4, base and random
    part, `MIS_PRIZE_PETEXP`, `MissionSdk.lua:51`, not in `RoleCommon.h`).
  - `string` quest text.
- Confirmed against the original client (`PacketCmd_SC.cpp:1764-1826`, `SC_MisPage`) and the three Lua writers.

**Server**

- `SendAcceptPage` (`MissionSdk.lua:2058-2113`): command 6, every current count 0, the text `begin.talk`.
- `SendDeliveryPage` (`MissionSdk.lua:1920-1952`): command 7, no needs, the text `result.talk`.
- `SendPendingPage` (`MissionSdk.lua:2115-2188`): command 8, the current counts (`GetNeedItemCount` for items,
  `GetNumFlag` for kills), the text `result.help`. `ObligeMission` (`:2054`) also sends it after a forced accept.
- The writers stop with a system message at an unknown need kind (`:2087-2090`, `:2162-2165`) and send no page.

**Client**

- `QuestPageDecoder` returns `QuestPageShownEvent(NpcId, State, Title, Details)`. Command 6 is `New`, 7 is `Ready`,
  8 is `InProgress`. The needs map to `QuestObjective` (item, kill, text). The rewards map to `QuestReward`; a kind
  above 4 is `Unknown`. A reward mode other than 0 is `All`.
- `NpcDialog.SetQuestPage` shows the page when the dialog is open for the same NPC. It removes the "Name:" prefix
  and the legacy line breaks from the text, as for a function page, and ends the wait.
- `NpcDialogWindow` shows the quest page in the same window (`QuestDetailsView`): the state as the section title
  (New quest, In progress, Ready to turn in), the name, the text with its markup and links, the objectives
  (`ObjectiveList`) and the rewards. Item and kill objectives show the names from the item and character tables. A
  new quest shows the needed count (×10); the other pages show "current/count". A page with no objectives hides the
  Objectives section. Rewards: an item shows its cell, name, count and item tooltip; money shows the gold amount;
  fame shows its amount. Trade tax and fairy experience show the range that the server can give: value 1 to value
  1 + value 2 - 1, because the server gives value 1 + `Rand(value 2)` (`AdjustTradeCess`, `NpcSdk.lua:1286-1320`;
  `AddPetExp`, `MissionSdk.lua:2248-2256`; `lua_Rand` gives 0 to n - 1, `NpcScript.cpp:515-530`). A value 2 of 0 or 1
  shows value 1 only. An `Unknown` reward is not shown.
- **The original client** shows value 1 only for the trade tax ("%d Commerce point", StringSet 717,
  `UIMemo.cpp:1274-1310`). For the fairy experience reward it shows a message box "Unknown quest reward message type!"
  (StringSet 718, `UIMemo.cpp:1312-1315`).
- The footer has Back and Accept (command 6), Complete (command 7) or a disabled Complete (command 8). In the
  select-one mode with rewards, the rewards of a ready page are selectable, and Complete stays disabled until one is
  selected (`NpcDialog.CanComplete`), as the original client does (`UIMissionForm.cpp:96-104`, `UIMemo.cpp:1526`).
- Back and Esc show the last function page again with no request, with the focus on the quest row.
- **The original client** shows the page in a separate form (`UIMissionForm.cpp:118-145`).

**Gaps**

- An unknown command or need kind makes the reader throw: the packet is dropped with a log line, and the dialog
  closes after 3 s. The original client also drops the packet (`PacketCmd_SC.cpp:1797-1801`, `:1820-1821`).
- A page for an NPC that is not the NPC of the open dialog, or with no open dialog (`ObligeMission`), is dropped.

---

## Quest log request (325), quest details request (326), abandon request (327)

**Types**

- Writers: `MissionLogRequest`, `MissionLogInfoRequest`, `MissionLogClearRequest` (`Messages/Mission/`) through
  `SyncQuestLogEncoder`, `SyncQuestDetailsEncoder`, `AbandonQuestEncoder` (`src/OpenPKO.Client.LegacyBridge/Quests/`).

**Payload**

- 325 (`CMD_CM_MISLOG`): no body (`PacketCmd_CS.cpp:576-582`).
- 326 (`CMD_CM_MISLOGINFO`) and 327 (`CMD_CM_MISLOG_CLEAR`): `u16` quest id (`PacketCmd_CS.cpp:584-602`).

**Server**

- `CharacterPrl.cpp:444-460`:
  - 325: `MisGetMisLog` (`Mission.cpp:1622`) sends the quest log (828).
  - 326: `MisGetMisLogInfo` (`Mission.cpp:1636`) finds the quest and calls the Lua `MissionLog` (`MissionSdk.lua:1804`),
    which sends the details (829). A quest that is not in the log gets no answer.
  - 327: `CCharacter::MisLogClear` (`Character.cpp:2209-2231`) refuses during a trade with a system message (517).
    Else `MisCancelRole` (`Mission.cpp:1855`) runs the cancel script, which clears the quest (831). A quest that is
    not in the log gives a system message. The script can refuse: on the testing server, the beginner quest "Tailor's
    Greetings" gives the notice "This quest cannot be abandoned!" and stays in the log.

**Client**

- `WorldScene` sends 325 when it starts (`SyncQuestLogCommand`).
- `QuestLog.List` and `QuestLog.Add` give a 326 for each quest, so that the client knows the objectives of all
  quests for `QuestCard`. A click on a quest in the Quest window and the opening of the window send 326 for the
  selected quest (`QuestLog.Select`).
- A bag change of the player (`BagChangedEvent`) sends 326 for each quest with an item objective whose shown count
  is above the count of the item in the bag, limited to the needed count (`QuestLog.SyncItemObjectives`). The server
  sends no 826 when a quest item goes out of the bag: `MisRefreshItemCount` (`Mission.cpp:707-744`, from
  `CCharacter::RefreshNeedItem`, `Character.cpp:3874`) sets the trigger count to the bag count, limited to the needed
  count, and 829 reads that count (`MisGetItemCount`, `Mission.cpp:690-705`).
- Abandon in the Quest window asks for a confirmation (`ConfirmPopup`), then sends 327 (`AbandonQuestCommand`).

**Gaps**

- The server does not refresh the NPC state after an abandon (no 825). The quest mark of the NPC and an open function
  page keep the old state until the next first page of the NPC (`RefreshMissionState`, `NpcSdk.lua:1369-1370`). A
  quest row of the old page gives a pending page (827, command 8) for a quest that is not in the log.

---

## Quest log (828)

**Types**

- Reader: `MissionLog` (`Messages/Mission/MissionLog.cs`) through `QuestLogDecoder`.

**Payload**

- `u8` count, then for each quest `u16` id and `u8` state: 0 in progress (`ROLE_MIS_PENDING_FLAG`), 1 complete, 2
  failed (`RoleCommon.h:89-91`). Confirmed against `SC_MisLog` (`PacketCmd_SC.cpp:1828-1845`).

**Server**

- `MisGetMisLog` (`Mission.cpp:1622-1634`): the answer to 325, and `MisEnterMap` (`Mission.cpp:2617-2653`) when the
  player enters a map (`Character.cpp:401`, `GameAppNet.cpp:537`).

**Client**

- `QuestLogDecoder` returns `QuestLogListedEvent`. `QuestLog.List` replaces the quests and keeps the details of the
  quests that stay. The selection stays, or goes to the first quest. `WorldScene` sends a 326 for each quest.
  `QuestPins.UnpinMissingQuests` drops the pins of quests that are not in the log.
- The Quest window shows the quests grouped by the kind in the quest table (`tables/quests.json`): normal, history,
  guild. A quest id that is not in the table shows with the name of its details (829) in the normal group, and
  its row and its `QuestCard` do not show until that name comes. The quest table of the reference client
  (`missioninfo.lua`) has only normal (1) and history (2) quests, so the guild group stays empty. When no row shows,
  the window shows "No quests yet." in the middle of its body.

**Gaps**

- None known.

---

## Quest details (829)

**Types**

- Reader: `MissionLogInfo` (`Messages/Mission/MissionLogInfo.cs`) through `QuestDetailsDecoder`.

**Payload**

- `u16` quest id, `string` name, then the content in the same layout as 827. Confirmed against `SC_MisLogInfo`
  (`PacketCmd_SC.cpp:1847-1897`) and `SendMissionLog` (`MissionSdk.lua:1837-1918`).

**Server**

- `SendMissionLog`, called from `MissionLog` (`MissionSdk.lua:1804-1835`) for the answer to 326. The text is
  `begin.talk`. A random quest sends the content of its current step.

**Client**

- `QuestDetailsDecoder` returns `QuestDetailsShownEvent`. `QuestLog.SetDetails` keeps the name and the details of a
  quest in the log, and drops details of other quests.
- The Quest window shows the selected quest with `QuestDetailsView`: the state, the name, the text, the objectives with
  "current/count" and the rewards. `QuestCard` shows the objectives of each quest.
- A click on a coordinate link in the text (`QuestLog.FollowLink`) or in a text objective of the Quest window or of
  a `QuestCard` (`QuestLog.FollowObjectiveLink`) walks the player, or shows a toast, as in
  [Quest text markup and links](#quest-text-markup-and-links).

**Gaps**

- None known.

---

## Quest log change (830)

**Types**

- Reader: `MissionLogChange` (`Messages/Mission/MissionLogChange.cs`) through `QuestLogChangeDecoder`.

**Payload**

- `u16` quest id, `u8` state. Confirmed against `SC_MisLogState` (`PacketCmd_SC.cpp:1916-1923`).
- `MisSetMissionFailure` (`Mission.cpp:1791-1810`) writes one more byte first, the index of the quest in the log
  (`:1801`). The reader skips it when the packet has 4 bytes.

**Server**

- `MisSetMissionComplete` (`Mission.cpp:1751`, state 1), from the Lua `SetMissionComplete` (`MissionSdk.lua:2458`).
- `MisSetMissionPending` (`Mission.cpp:1771`) also writes state 1, not 0. No caller was found.
- `MisSetMissionFailure` (`Mission.cpp:1791`, state 2, with the extra index byte), from the Lua `SetMissionFailure`
  (`MissionSdk.lua:3848`).

**Client**

- `QuestLogChangeDecoder` returns `QuestLogStateChangedEvent`. `QuestLog.ChangeState` changes the state. A complete
  quest shows the completed tone on its `QuestCard`, a failed quest the failed tone.

**Gaps**

- The original client reads the failure packet as id = index and low byte, state = high byte of the id, and so it
  does not show the failure correctly. Our reader skips the index byte.

---

## Quest log clear (831) and quest log add (832)

**Types**

- Readers: `MissionLogClear` and `MissionLogAdd` (`Messages/Mission/`) through `QuestLogClearDecoder` and
  `QuestLogAddDecoder`.

**Payload**

- 831: `u16` quest id. 832: `u16` quest id, `u8` state. Confirmed against `SC_MisLogClear` and `SC_MisLogAdd`
  (`PacketCmd_SC.cpp:1899-1914`).

**Server**

- 831: `MisLogClear` (`Mission.cpp:1676`), from `MisClearRole` (`Mission.cpp:1891-1929`): the Lua `ClearMission`
  (`MissionSdk.lua:1211`, `:3676`) when a quest is completed or abandoned, and the GM command (`CharacterSuperCmd.cpp:477`).
- 832: `MisLogAdd` (`Mission.cpp:1685`), from `MisAddRole` (`Mission.cpp:1706-1722`) when a quest is accepted, with
  state 0. `MisAddRole` checks `ROLE_MAXNUM_FLAG` (16, `RoleCommon.h:30`), but the log holds `ROLE_MAXNUM_MISSION`
  (10) quests (`m_Mission`, `Mission.h:174`). An accept checks `IsMissionFull` first, but the GM command `&addmission`
  does not: an 11th quest writes past the log, and after a new login the server sends entries with quest id 0.

**Client**

- `QuestLogClearDecoder` returns `QuestLogRemovedEvent`; `QuestLog.Remove` removes the quest and moves the selection
  to the first quest. `QuestLogAddDecoder` returns `QuestLogAddedEvent`; `QuestLog.Add` adds the quest at the end (or
  changes its state when it is already in the log), and `WorldScene` sends 326 for it.
- A new quest (832 for an id that is not in the log) is pinned with auto-pin on (`QuestPins.PinAcceptedQuest`). A
  removed pinned quest (831) is unpinned, and with auto-pin on the newest quest that is not pinned takes its place
  (`QuestPins.UnpinRemovedQuest`).
- After Accept or Complete on a quest page, they come before the function page that the dialog asked for.

**Gaps**

- A second 832 for a quest in the log (a failed quest accepted again) changes the state of the one entry. The server
  then holds two entries with that id, and the count of the Quest window is one lower than the server count.

---

## Trigger action (826)

**Types**

- Reader: `TriggerAction` (`Messages/Mission/TriggerAction.cs`) through `TriggerActionDecoder`.

**Payload**

- `u8` trigger kind, `u16` id, `u16` count, `u16` current count. Confirmed against `SC_TriggerAction`
  (`PacketCmd_SC.cpp:1925-1934`). The packet has no quest id.

**Server**

- `CCharMission::KillWare` (`Mission.cpp:661`): kind 2 (`TE_KILL`), the character id, the needed count and the new
  count.
- `CCharMission::GetItem` (`Mission.cpp:808`): kind 5 (`TE_GET_ITEM`), the item id, the needed count and the new count.
- `GotoMap` (`:976`, kind 7, map id, x, y), `LevelUp` (`:1048`, kind 8), `CharBorn` (`:1101`, kind 0, zeros) and
  `EquipItem` (`:1146`, kind 6, the item id in the count field) give no objective progress.

**Client**

- `TriggerActionDecoder` returns `QuestProgressChangedEvent` for kinds 2 (kill) and 5 (item), and `null` for the other
  kinds. `QuestLog.ApplyProgress` changes the current count of each objective of each quest with the same kind and
  target id. `QuestCard` and the Quest window show the new count at once, with a 1.2 s flash: the count turns
  `objective-list.text.flash`, and a background fades behind the row, clear at the left and
  `objective-list.background.flash` at the right. `ObjectiveList` keeps the flash when it gets its objectives again, so
  the details (829) that the bag check (326) asks for after an item pickup do not stop it. A card or a Quest window
  that shows another quest stops it.
- `QuestProgressAnnouncer` makes the progress text, which shows as the screen text (`ScreenText`, one third down the
  screen, 3 s linear fade, a new text replaces the last one): "killed [name] current / count!" with the name from the
  character table for a kill, "Obtained [name] current / count!" with the name from the item table for an item
  (StringSet 3 and 289). An id that is not in the table shows "Unknown" (StringSet 2) as the name.
- A kill progress waits while the attack target of the player (`PlayerAttack.Target`) is alive. It shows when that
  character dies on the client (`WorldScene.KillCharacter`) or leaves the view. With no attack target, or a dead one,
  it shows at once. A map entry (`WorldScene.ResetWorldState`) drops the texts that wait. This is the same as the
  original client: `NetTriggerAction` (`NetProtocol.cpp:2474-2532`) gives a `CMissionTrigger` to `AddDieExec` of the
  target of `CWaitAttackState`, and `CActor::ExecDied` (`Actor.cpp:189-201`) runs it at the death
  (`STReadyDie.cpp:71`) or when the character disappears (`ExecAllNet`, `NetProtocol.cpp:710`).
- **The original client** also adds each screen text to the system chat (`CGameApp::ShowMidText`,
  `GameAppInterface.cpp:806-819`). It draws the text in red-orange (`0xF01000`, `GameAppRender.cpp:162-171`); the
  client uses the white scene text.

**Gaps**

- The other trigger kinds are dropped. They carry no objective. The original client shows nothing for them either,
  except for kind 1 (`TE_NPC`), which shows "Unknown trigger" (StringSet 290). The server sends no kind 1.
- The progress text does not go to the system chat, because the client has no chat yet.
- Two quests that need the same item or monster both get the count. The server counts each trigger separately, so
  the counts can differ. The next 829 corrects them.

---

## NPC state change (825)

**Types**

- Reader: `NpcStateChange` (`Messages/Mission/NpcStateChange.cs`) through `NpcStateChangeDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Quests/NpcStateChangeDecoder.cs`).

**Payload**

- `u32` NPC world id, `u8` NPC state. Confirmed against `SC_NpcStateChange` (`PacketCmd_SC.cpp:1936-1942`) and pinned
  on a capture from the test server.
- The state is a bit mask (`RoleCommon.h:71-74`): 1 `ROLE_MIS_ACCEPT` (a quest to accept), 2 `ROLE_MIS_DELIVERY` (a
  quest to turn in), 4 `ROLE_MIS_PENDING` (a quest in progress), 8 `ROLE_MIS_IGNORE` (a quest that the NPC does not
  show). The same byte comes in `NpcShow.NpcState` of a [BeginSee](view.md#npcshow-leaninfo-face).

**Server**

- `CCharacter::ResetMissionState` (`Character.cpp:2165-2182`) is the only writer. It clears the mission state of the
  NPC, runs the `NpcState` Lua function of the NPC again (`CTalkNpc::MissionProc`, `NPC.cpp:297-334`) and sends the
  new state to the player only.
- Lua calls it through `RefreshMissionState` (`MissionSdk.lua:2419-2424`):
  - When the dialog of a talk NPC opens: the first page of a talk page request (`NpcSdk.lua:1369-1370`).
  - After the player accepts a quest (`MissionSdk.lua:1436`) and after the player turns in a quest
    (`MissionSdk.lua:1654`). A world quest sends nothing.
  - From an NPC dialog function `RefreshMissionState` (`NpcSdk.lua:621-622`).

**Client**

- `NpcQuestMarkMapper` maps the bit mask to one `NpcQuestMark`, in this order: 2 to `Ready`, 1 to `New`, 4 to
  `InProgress`, all else (0 and 8) to `None`. The original client picks the model in the same order
  (`CCharacter::setNpcState`, `Character.cpp:2016-2056`).
- `NpcStateChangeDecoder` returns `NpcQuestMarkChangedEvent`. `WorldScene.ChangeQuestMark` gives the mark to the
  character with that world id (`Character.ChangeQuestMark`), and ignores an NPC that is not in view.
- `HeadMark` shows the model of the mark over the nameplate: `sighyellow`, `sighgreen` or `sighgray`. A GM mark from
  `CharacterState.GmLevel` (`gm`, or `hd` for GM levels 21 to 30) wins over the quest mark.

**Gaps**

- None known.

---

## Quest text markup and links

The quest text of 827 and 829, the text objectives (need kind 5) and the NPC talk pages (801, 802) use the same
markup. `MarkupParser` (`src/OpenPKO.Client/Features/NpcDialogs/MarkupParser.cs`) reads it. `QuestText` shows it.

**Original client**

- `CMemoEx::ParseScript` (`UIMemo.cpp:1321-1515`) reads the text as a color state: `<` and a letter `b`, `p`, `y`,
  `r`, `g` or `j` set the color of the next text, and `>` sets the default color again. `<n` breaks the line and `<t`
  indents, with or with no `>` after the letter. For another letter it drops only the `<`, so the letter and the next
  text show in the current color. A tag with no `>` keeps its color up to the next tag or the end of the text.
- Only the Quest window has a click handler (`CMisLogForm::_ItemClickEvent`, `UIMisLogForm.cpp:622-773`). The NPC
  quest form has none (`UIMissionForm.cpp:43`). The click works on the text of any color run, not only a `<j>` run
  (`UIMemo.cpp:1545-1566`). The run must be `place(x,y)` with `)` as its last character, and x and y from 0 to 4096.
  A place that is not on the current map, or a ship, gives a message box. A run that the 32-byte line wrap cuts is
  joined to one neighbor run of the same color only, so a click on a long run can do nothing. A place name in the
  parentheses (for example `(加纳1773,2517)`) makes `std::stoi` throw, and the client stops.

**Client**

- `MarkupParser` reads the same color state. Each kind of part has its color: `b` NPC, `p` and `j` place, `y` item,
  `r` target, `g` muted. `QuestText` shows `<t` as a line break, not as an indent, and shows nothing for it at the
  start of the text. So `<n><t` leaves an empty line between two paragraphs.
- A coordinate pair `(x, y)` makes a link: ASCII or full-width parentheses, a space before or after the comma, and an
  optional place name in the parentheses (for example `(Magical Ocean 1381,3134)`). A pair above 4096 is not a link.
  A tag whose text ends with a pair is one link, and its place is the text before the pair (for example
  `<jArgent City(1056,2921)>` or `<pAscaron (1497, 1707)>`). A pair in other text is a link of its own, and the text
  before and after it keeps its kind. A pair with no parentheses (`at 1254,3491`) is plain text.
- The links are in the quest text, the text objectives and the NPC talk text, in the NPC dialog, the Quest window and
  `QuestCard`. A click (`NpcDialog.FollowLink`, `NpcDialog.FollowObjectiveLink`, `QuestLog.FollowLink`,
  `QuestLog.FollowObjectiveLink`) walks the player to the point with the navigator. `LinkPlaceLookup.IsOnMap` reads
  the place of the link: a map name, an NPC name or an area name that is not on the current map gives the toast "This
  place is on a different map.". For a place that is not in the tables, or no place, the map of the NPCs (`npcs.json`)
  up to 12 units from the point is the map of the link. With no NPC there, or with NPCs of two maps there, the link
  walks on the current map, as in the original client. In the quest scripts, 621 of the 1527 coordinate pairs are up
  to 2 units from an NPC, and up to 12 units no pair has NPCs of two maps.

**Gaps**

- The client makes more links than the original client: also the pairs in the NPC quest form, in plain text with
  text after the `)`, and with a place name in the parentheses. The original client cannot click these, or stops.
- A link with no place, or with a place that is not in the tables, and with no NPC up to 12 units from its point,
  counts as a point on the current map, also for the quest points of the minimap and the map window
  (`LinkPlaceLookup.ListQuestPoints`). The point can be on another map, for example a hunt area on another map or a
  floor of a dungeon.
- `<j>` with no text in the original client makes the next text link-colored up to the next `>`
  (`UIMemo.cpp:1360-1367`). The client shows that text in its own kind.
