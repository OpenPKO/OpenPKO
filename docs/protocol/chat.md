# Chat packets

`Messages/` is short for `src/Top.Legacy.Protocol/Messages/`.

## Say (1)

**Type**

- C→S, through the gate to the game server, opcode 1 (`CMD_CM_SAY`). Writer: `SayRequest`
  (`Messages/Chat/SayRequest.cs`) through `SayEncoder` (`src/Top.Client.LegacyBridge/Chat/SayEncoder.cs`).

**Payload**

- `string` text, nothing else. Confirmed against the client send (`ProCirculateCS.cpp:518-524`, `CProCirculate::Say`,
  one `WriteSequence` of the text and its terminating zero), the gate (`ToClient.cpp:497`, one `ReadString`) and the
  game server (`CharacterPrl.cpp:343`, one `READ_SEQ`).

**Server**

- The gate (`ToClient.cpp:485-531`):
  - `:502`: a line that starts with `&` goes to `ToClient::DoCommand` (`:80-101`). Its body is commented out and it
    always gives `false`, so the line continues.
  - `:506-509`: a line that holds `#21` is dropped. No message.
  - `:511-526`: a muted player (`m_estop`) gets a system message 517 (`CMD_MC_SYSINFO`), and the line is dropped.
  - Else `:529`: the gate sends the packet on to the game server.
- The game server (`CharacterPrl.cpp:325-385`), in this order. A system message is opcode 517 to self
  (`CCharacter::SystemNotice`, `Character.cpp:2003-2019`):
  - `:328-333`: the server drops a line that comes less than `say_interval` after the last line that passed this
    check. The sender gets a system message (do not chat so often). The check counts every line, GM commands too.
    A dropped line does not restart the interval. The interval is a config value in seconds (`Config.cpp:253-255`).
    Its default in the code is 3 s (`Config.cpp:42`); `server/GameServer/GameServer00.cfg:42` sets 1 s, the other
    configs 0.
  - `:336-341`: a character with no map: the line is only logged.
  - `:346-354`: a line that starts with `&` is a GM command. GM level 0 or more than 150 gets a system message (no
    permission). Else `CCharacter::DoCommand` (`CharacterSuperCmd.cpp:22`) splits the command word at the first
    space and runs `DoGMCommand` (`:65`). The command words come from the server config (`Config.cpp:419-541`).
    Two that the test tools use:
    - `&make <item id>,<count>` (`CharacterSuperCmd.cpp:727-772`): a count outside 0-100 becomes 10. A third value
      is the spawn type. With four values, the fourth value selects the bag (1) or the ground, and the server ignores
      the third value. In the bag, `AddItem` (`Character.cpp:3509-3541`) puts the items in the first free bag slots.
      It sends a KITBAG NotiAction to self and a system message that names the item. A full bag gives ITEM_FAILED
      -4 (see [actions.md](actions.md#item_failed-15)); an unknown item id gives a system message.
    - `&attr <attribute id>,<value>[,<world id>]` (`CharacterSuperCmd.cpp:775-818`) sets one attribute
      (`ChaAttrType.h`: 0 level, 4 job) and sends the attribute sync 509.
  - `:356-359`: a line that starts with `$$` goes to `DoCommand_CheckStatus`.
  - Else `:368-370`: the Lua function `HandleChat` (`server/GameServer/Addons/chathandler.lua:15`) runs. It takes a
    line that starts with `/` as a script command: it answers with a notice and drops the line. `:371-375`: on a
    blind-chaos map a PK player gets a system message, and the line is dropped.
  - Else `:377-382`: `CMD_MC_SAY` (501) with the speaker's world id, the text and the chat colour goes to the
    eyeshot.

**Client**

- `SayCommand(Text)` (`src/Top.Client.Messages/Chat/Commands/SayCommand.cs`). Only `Top.Client.Cli` sends it now:
  the `say <text...>` step. The step keeps the `--say-interval` (default 1 s) and 0.1 s more between two lines, so
  that the server does not drop a line. The game client has no chat UI yet.
- **The original client** sends opcode 1 from the chat input on the sight channel (`UICozeForm.cpp:988-1013`), for a
  face with Ctrl and a digit (`UICozeForm.cpp:1436`, the text `***<digit>`), and from the face menus
  (`UICozeForm.cpp:1777`, `UIStartForm.cpp:1193`). On the sight channel it refuses the same line twice in 1 s with a
  message of its own, filters the text (`CTextFilter::Filter`) and replaces `#21` with `#99`.

**Gaps**

- A line that the server drops, and a GM command that it refuses, give a system message 517. The client shows it as
  a toast (see [System message (517)](#system-message-517)), but it does not hold the line back.
- `CMD_MC_SAY` (501) has no decoder: the client does not show chat.
- Our sender does not filter the text and does not replace `#21`. The gate drops a line that holds `#21`.

---

## System message (517)

**Type**

- S→C from the game server, the gate and the group server, opcode 517 (`CMD_MC_SYSINFO`). Reader: `SystemInfo`
  (`Messages/Chat/SystemInfo.cs`) through `SystemInfoDecoder` (`src/Top.Client.LegacyBridge/Chat/SystemInfoDecoder.cs`).

**Payload**

- One sequence: `u16` length, the text and its terminating zero. The game server writes it with `WRITE_SEQ` and
  `strlen + 1` (`Character.cpp:2016-2017`), the gate and the group server with `WriteString` (`GateServer.cpp:357`,
  `ToClient.cpp:92`, `GroupServer/Player.cpp:279`). Both forms are the same bytes, so the reader reads one string.
  `Player.cpp:754-757` writes a `u32` character id after the text; the reader stops after the text. Confirmed against
  `SC_SysInfo` (`PacketCmd_SC.cpp:491-501`).

**Server**

- `CCharacter::SystemNotice` (`Character.cpp:2003-2019`): the game server and every script `SystemNotice(role,
  text)`. Examples: a refused chat line (see Say), a quest condition that fails ("Please ensure that you have a Medal
  of Honor", `MissionSdk.lua:783`), a full quest log for a random quest (`MissionSdk.lua:1704-1709`), an abandon during
  a trade (`Character.cpp:2209-2231`) and the script errors of `MissionProc`.
- Party messages (`CharacterCmd.cpp:1423`), duel results (`CharacterCmd.cpp:2594-2655`), world notices
  (`GameApp.cpp:1383`, `:1524`, `SubMap.cpp:236`), the gate (`ToClient.cpp:92`, `:522`, `:636`,
  `ToGameServer.cpp:454`) and the group server (`GroupServerApp.cpp:138`, `GroupServerAppServ.cpp:1422`,
  `Guild.cpp:76`).

**Client**

- `SystemInfoDecoder` returns `ServerNoticeReceivedEvent(Text)`. `WorldScene` shows the text as a
  `Toast`, as it comes (no localization), and ends the wait of an option in the NPC dialog (`NpcDialog.StopWaiting`). It does not end the wait of a quest
  action, which waits for the first page of the NPC.
- **The original client** shows the text in the system channel of the chat window (`NetSysInfo`,
  `NetProtocol.cpp:1312-1317`).

**Gaps**

- The client has no chat window. A system message shows as a toast until a chat window exists. A new toast replaces
  the last one, so two messages that come together show only the second.
- Messages in the lobby (before the world) have no subscriber and are dropped.

---

## Screen notice (860)

**Type**

- S→C from the game server, opcode 860 (`CMD_MC_BICKER_NOTICE`). Reader: `ScreenNotice`
  (`Messages/Chat/ScreenNotice.cs`) through `ScreenNoticeDecoder`
  (`src/Top.Client.LegacyBridge/Chat/ScreenNoticeDecoder.cs`).

**Payload**

- One `string`. Confirmed against `CCharacter::BickerNotice` (`Character.cpp:1967-1982`) and `SC_BickerNotice`
  (`PacketCmd_SC.cpp:523-529`).

**Server**

- The scripts `BickerNotice(role, text)`: quest results ("Quest slots are all taken. accept quest failed!",
  "Inventory space insufficient, ...", "Quest[name]has failed, ...", "Quest[name]Successfully completed delivery!",
  `MissionSdk.lua:1373-1541`, `:1791`, `:2013`, `:3742`), shops and ship loads (`NpcSdk.lua:1067-1344`), item, skill and
  forge scripts (`calculate/*.lua`).
- The game server: boat building (`CharBoat.cpp`) and the sites in `Character.cpp`, `CharacterCmd.cpp`,
  `CharacterPrl.cpp`, `GameAppNet.cpp` and `NpcScript.cpp` (42 calls).

**Client**

- `ScreenNoticeDecoder` returns `ServerNoticeReceivedEvent(Text)`. `WorldScene` shows the text as a `Toast`,
  as it comes, and ends the wait of an option in the NPC dialog.
- **The original client** shows the text in the middle of the screen (`NetBickerInfo`, `NetProtocol.cpp:1302-1305`).

**Gaps**

- The server text is English and is not localized.
