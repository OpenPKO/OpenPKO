# NPC dialog packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the NPC dialog: the request talk packet with the talk page sub-command (301 with 302) and with the
  function item sub-command (301 with 303), the talk page (801), the function page (802) and the close talk (803).
- The client uses the term "NPC dialog" (`CONTEXT.md`). The protocol layer keeps the legacy names.
- The readers and the writer are pinned on bytes built by hand from the confirmed C++ source and the Lua scripts. No
  capture from the server pins them yet.
- The game server does not check the distance between the player and the NPC (`NPC.cpp:261-266` is a comment). The
  300 cm talk range is a client rule only (`STNpcTalk.cpp:37`).
- The Lua scripts write the function page in three forms, and two of them are not the form the original client reads
  (see Gaps).

---

## Request talk (301) with the talk page sub-command (302)

**Types**

- Writer: `TalkPageRequest` (`Messages/Talk/TalkPageRequest.cs`) through `OpenNpcDialogEncoder`.

**Payload**

- `u32` NPC world id, `u16` sub-command `CMD_CM_TALKPAGE` (302), `u8` page id. The client always sends page 0
  (`ROLE_FIRSTPAGE`, `RoleCommon.h:56`). Confirmed against the original client (`PacketCmd_CS.cpp:325-333`,
  `CS_RequestTalk`) and the Lua handler (`MisSdk/NpcSdk.lua:1365-1367`, `ReadWord` then `ReadByte`).
- The same opcode carries the sub-commands 303 (`CMD_CM_FUNCITEM`, select an option, see the next section) and 322
  (`CMD_CM_MISSION`, the quest page, see [quests.md](quests.md#request-talk-301-with-the-mission-sub-command-322)).

**Server**

- `CharacterPrl.cpp:386-410`: the handler drops the request with no answer when the player trades, is on a ship, has a
  stall, has no talk control (`enumACTCONTROL_TALKTO_NPC`), has a locked bag, or has no item control
  (`CharacterPrl.cpp:388-390`). It then finds the NPC in the view of the player (`FindCharacter`, `:399`). An NPC that
  is not found gets no answer.
- `CTalkNpc::MsgProc` (`NPC.cpp:220-275`) refuses with a system notice for the same states (trade, ship, stall, talk
  control, bag lock) and calls the Lua `NpcProc` (`MisSdk/ScriptSdk.lua:438`).
- `NpcProc` answers an NPC with no script data with a function page "Name: Hi! You are looking for me? I am quite busy
  right now" (`MisSdk/ScriptSdk.lua:440-444`). `GetCharName` gives the full NPC name.
- `MsgProc` (`MisSdk/NpcSdk.lua:1358`) reads the sub-command. For 302 with page 0 it refreshes the quest state and
  sends the first page (`JumpPage`, a function page) or runs the start trigger of the NPC (`:1369-1379`). Page 255
  (`ROLE_CLOSEPAGE`) sends close talk (`:1380-1381`).

**Client**

- **Click on an NPC within 300 cm:** `PlayerController` emits `NpcClicked`. `WorldScene.ClickNpc` calls
  `NpcDialogRequest.Start`, which gives `OpenNpcDialogCommand(NpcId)` and the NPC position. `WorldScene` sends the
  command and turns the character to the NPC (`CharacterMotion.FaceToward`).
- **Click on an NPC further than 300 cm:** `NpcDialogRequest.Start` gives a walk target 200 cm from the NPC on the side
  of the player, as the original client does (`MouseDown.cpp:586-591`). `WorldScene` calls `PredictedMotion.MoveTo`.
  `NpcDialogRequest.Update`, called each frame, gives the command when the player comes within 300 cm. A ground click
  (`NpcDialogRequest.Cancel`), a click on another NPC, a walk that stops out of range and an NPC that leaves the view
  cancel the request.
- **The original client** sends the request once the walk ends (`CNpcState::_Start`, `STNpcTalk.cpp:28-45`), and drops
  it if the player is then further than 300 cm.

**Gaps**

- The request has no answer when the server drops it (trade, ship, stall, bag lock). The client shows nothing. With
  a stall open, or another state that turns off NPC talk (`StateRestriction.NpcDialog`), the client sends no request
  (`StateRestrictions.CanTalkToNpcs`).

---

## Request talk (301) with the function item sub-command (303)

**Types**

- Writer: `FunctionItemRequest` (`Messages/Talk/FunctionItemRequest.cs`) through `SelectNpcDialogOptionEncoder`.

**Payload**

- `u32` NPC world id, `u16` sub-command `CMD_CM_FUNCITEM` (303), `u8` page id, `u8` option index. The page id is the
  page byte of the last function page. The option index starts at 0. Confirmed against the original client
  (`PacketCmd_CS.cpp:336-346`, `CS_SelFunction`) and the Lua handler (`MisSdk/NpcSdk.lua:1425-1427`, two `ReadByte`).

**Server**

- `CharacterPrl.cpp:386-410` and `CTalkNpc::MsgProc` (`NPC.cpp:220-275`) drop or refuse the request in the same states
  as the talk page request (see above).
- `MsgProc` (`MisSdk/NpcSdk.lua:1425-1466`): a page id with no page data and an option with no function get a
  `SystemNotice` and no page. The handler adds 2 to the index when the page has a talk text, or 1 when it has a text
  item, so that index 0 is the first option.
- The function of the option gives the answer (`MisSdk/NpcSdk.lua:1468-1560`): `JumpPage` sends a function page,
  `FuncPage` sends a function page with no text (see Gaps of the function page), `CloseTalk` and `RandToMap` send close
  talk. `GoTo` moves the player. `SalePage`, `BuyPage`, `TradeGoods` and the `Open...` functions send the packet of
  another window (trade, forge, repair and others) and no page.

**Client**

- **Click on an option row, or Enter on the focused row:** `NpcDialogWindow` emits `OptionSelected` or
  `FocusedRowSelectRequested`. `WorldScene` calls `NpcDialog.SelectOption` or `NpcDialog.SelectFocusedRow`,
  which gives `SelectNpcDialogOptionCommand(NpcId, PageId, OptionIndex)` and disables the rows until the next page.
  Up and Down move the focus over the quest rows first, then the option rows.
- **No page and no close in 3 s:** `NpcDialog.CloseByTimeout` closes the dialog.
- **A system message or a screen notice while the rows wait** (for example a `SystemNotice` refusal): `WorldScene`
  calls `NpcDialog.StopWaiting`, so the rows are enabled again.
- **A link option** (starts with `@` and contains `http`) sends no command. The window shows a `ConfirmPopup` with the
  web address. Confirm opens the address with `OS.ShellOpen`.
- **The original client** closes the form after each selection and opens it again on the next page
  (`UINpcTalkForm.cpp:207`), and opens a web address with no confirmation (`UINpcTalkForm.cpp:193`).

**Gaps**

- An option whose function sends the packet of another window (forge and others) gets no page. The dialog closes
  after 3 s. The client does not read these packets yet. The trade page, the harbor list, the ship build start and the
  repair start ([repair.md](repair.md#begin-item-repair-546)) close the dialog at once.
---

## Talk page (801)

**Types**

- Reader: `TalkPage` (`Messages/Talk/TalkPage.cs`) through `TalkPageDecoder`.

**Payload**

- `u32` NPC world id, `u8` command, `string` text. Confirmed against the original client (`PacketCmd_SC.cpp:1344-1353`,
  `SC_TalkInfo`) and the Lua writers.

**Server**

- `SendTalkPage` (`MisSdk/NpcSdk.lua:93-101`): no caller in the scripts.
- `SendDebugPage` (`MisSdk/NpcSdk.lua:171-179`): command 255 (`ROLE_CLOSEPAGE`). No caller in the scripts.
- `HelpInfoX(role, npc, text)` (`Addons/packet.lua:18-29`): NPC id `0xFFFFFFFF` when `npc` is not an NPC, command
  255. The scripts call `HelpInfoX(role, 0, text)` for refusals, for example "Insufficient gold. Unable to create"
  (`calculate/exp_and_level.lua:26`). `MisSdk/NpcSdk.lua:181` also defines `HelpInfoX`, which writes
  `CMD_MC_HELPINFO` (804). The definition that loads last wins.

**Client**

- `TalkPageDecoder` returns `NpcDialogPageShownEvent(NpcId, Command as PageId, Text)` with no options and no quests. `WorldScene` gives it to
  `NpcDialog.SetPage` with the name of the NPC from the character registry, and shows the dialog. A page for an NPC
  that is not in view (for example id `0xFFFFFFFF`) shows with an empty title and does not close by distance.

**Gaps**

- The command byte travels as the page id. Nothing reads it yet.

---

## Function page (802)

**Types**

- Reader: `FunctionPage` and `FunctionPageQuest` (`Messages/Talk/FunctionPage.cs`, `FunctionPageQuest.cs`) through
  `FunctionPageDecoder`.

**Payload**

- `u32` NPC world id, `u8` page id, `string` text, `u8` option count, one `string` for each option, `u8` quest count,
  and for each quest a `string` title and a `u8` state. Confirmed against the original client
  (`PacketCmd_SC.cpp:1355-1384`, `SC_FuncInfo`) and `SendMissionPage` (`MisSdk/NpcSdk.lua:233-258`).
- Quest states: 1 can accept, 2 ready to turn in, 4 in progress (`ROLE_MIS_ACCEPT`, `ROLE_MIS_DELIVERY`,
  `ROLE_MIS_PENDING`, `RoleCommon.h:71-73`).
- The reader reads no quest count when the packet ends after the options: that is zero quests.

**Server**

- `SendMissionPage` (`MisSdk/NpcSdk.lua:233-258`): the full form. `JumpPage` sends it for the first page and each
  page of the NPC (`:411`, `:428`, `:461`), with zero quests when the NPC has none.
- `SendPage` (`MisSdk/NpcSdk.lua:214-231`): no quest count byte. `NpcProc` sends it for an NPC with no script data
  (`MisSdk/ScriptSdk.lua:443`).
- `SendFuncPage` (`MisSdk/NpcSdk.lua:196-212`): no text string and no quest count. `FuncPage` sends it
  (`MisSdk/NpcSdk.lua:484`).

**Client**

- `FunctionPageDecoder` returns `NpcDialogPageShownEvent(NpcId, Page, Text, Options, Quests)`. The quest states map
  to `NpcDialogQuestState`: 2 is `Ready`, 1 is `New`, 4 and an unknown state are `InProgress`.
- `NpcDialog.SetPage` keeps up to 8 options (`ROLE_MAXNUM_FUNCITEM`, `RoleCommon.h:20`). An option that starts with `@`
  loses the `@`. If it then contains `http`, the text before `http` is the row text and the rest is the web address,
  as in the original client (`UINpcTalkForm.cpp:83-96`). The quests are sorted Ready, New, In progress.
- `NpcDialogWindow` shows the quests as `QuestRow`s under a "Quests" `SectionHeader`, and the options as
  `ChoiceRow`s. Each section is hidden when it has no rows. A page for another NPC replaces the dialog. A click on a
  quest row asks for its quest page (see [quests.md](quests.md#quest-page-827)) with the index of the quest in this
  packet, not in the sorted list.

**Gaps**

- The options after the eighth are dropped. `JumpPage` sends more than 8 options when the script sets a larger
  `count` on the page (`MisSdk/NpcSdk.lua:385-388`), and `FuncPage` can send 9 (`ROLE_MAXNUM_PAGEITEM`,
  `MisSdk/NpcSdk.lua:86`). The original client also keeps 8.
- A `SendFuncPage` packet has no text: the reader reads the option count as the start of the text length and throws or
  reads wrong text. The original client reads it the same way.

---

## Close talk (803)

**Types**

- Reader: `CloseTalk` (`Messages/Talk/CloseTalk.cs`) through `CloseTalkDecoder`.

**Payload**

- `u32` NPC world id. Confirmed against the original client (`PacketCmd_SC.cpp:1386-1391`, `SC_CloseTalk`) and
  `SendClosePage` (`MisSdk/NpcSdk.lua:260-266`).

**Server**

- `SendClosePage` (`MisSdk/NpcSdk.lua:260-266`): `CloseTalk` (`:488-490`), a request for page 255 (`:1380-1381`),
  `RandToMap` (`:499-500`), an option that moves the player to another map (`:651`) and `Addons/npcexploit.lua:151`.

**Client**

- `CloseTalkDecoder` returns `NpcDialogClosedEvent(NpcId)`. `NpcDialog.CloseByServer` closes the dialog when the id is
  the NPC of the open dialog.
- **The original client** closes the form for any NPC id (`UINpcTalkForm.cpp:320-327`).

**Gaps**

- A close for another NPC keeps the dialog open. This differs on purpose from the original client: the open dialog
  shows the last NPC that sent a page.
