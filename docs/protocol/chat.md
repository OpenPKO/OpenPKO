# Chat packets

`Messages/` is short for `src/OpenPKO.Legacy.Protocol/Messages/`.

## Say (1)

**Type**

- C→S, through the gate to the game server, opcode 1 (`CMD_CM_SAY`). Writer: `SayRequest`
  (`Messages/Chat/SayRequest.cs`) through `SendLocalMessageEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/SendLocalMessageEncoder.cs`).

**Payload**

- `string` text, nothing else. Confirmed against the client send (`ProCirculateCS.cpp:518-524`, `CProCirculate::Say`,
  one `WriteSequence` of the text and its terminating zero), the gate (`ToClient.cpp:497`, one `ReadString`) and the
  game server (`CharacterPrl.cpp:343`, one `READ_SEQ`).

**Server**

- The gate (`ToClient.cpp:485-531`):
  - `:502`: a message that starts with `&` goes to `ToClient::DoCommand` (`:80-101`). Its body is commented out and it
    always gives `false`, so the message continues.
  - `:506-509`: a message that holds `#21` is dropped. No message.
  - `:511-526`: a muted player (`m_estop`) gets a system message 517 (`CMD_MC_SYSINFO`), and the message is dropped.
  - Else `:529`: the gate sends the packet on to the game server.
- The game server (`CharacterPrl.cpp:325-385`), in this order. A system message is opcode 517 to self
  (`CCharacter::SystemNotice`, `Character.cpp:2003-2019`):
  - `:328-333`: the server drops a message that comes less than `say_interval` after the last message that passed this
    check. The sender gets a system message (do not chat so often). The check counts every message, GM commands too.
    A dropped message does not restart the interval. The interval is a config value in seconds (`Config.cpp:253-255`).
    Its default in the code is 3 s (`Config.cpp:42`); `server/GameServer/GameServer00.cfg:42` sets 1 s, the other
    configs 0.
  - `:336-341`: a character with no map: the message is only logged.
  - `:346-354`: a message that starts with `&` is a GM command. GM level 0 or more than 150 gets a system message (no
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
  - `:356-359`: a message that starts with `$$` goes to `DoCommand_CheckStatus`.
  - Else `:368-370`: the Lua function `HandleChat` (`server/GameServer/Addons/chathandler.lua:15`) runs. It takes a
    message that starts with `/` as a script command: it answers with a notice and drops the message. `:371-375`: on a
    blind-chaos map a PK player gets a system message, and the message is dropped.
  - Else `:377-382`: `CMD_MC_SAY` (501) with the speaker's world id, the text and the chat color goes to the
    eyeshot.

**Client**

- `SendLocalMessageCommand(Text)` (`src/OpenPKO.Client.Messages/Chat/Commands/SendLocalMessageCommand.cs`).
  `SendLocalMessageEncoder` writes each `#21` of the text as `#99`, because the gate drops a message that holds `#21`.
  The game client and the CLI use the same encoder.
  - The game client: Enter in the chat input (`ChatPanel`, `src/OpenPKO.Client/Features/Chat/ChatPanel.cs`) while the send
    target is Local. `ChatLog.Submit` sends nothing for an empty text or a text of only spaces. `WorldScene` sends the
    command for `HudScreen.ChatSendRequested`. A message that starts with `/`, `&` or `$$` goes out as typed. The input
    accepts at most 100 characters (`ChatLog.LongestTextLength`). GBK uses 1 or 2 bytes for a character, so a message
    stays in the 200 bytes that the GroupServer accepts for the other channels (`GroupServerAppChat.cpp:129`, `:196`,
    `:246`). The gate and the game server have no length check for a Local message. The client adds no message at the
    send: the own message shows when the server returns it in 501.
  - `OpenPKO.Client.Cli`: the `say <text...>` step. The step keeps the `--say-interval` (default 1 s) and 0.1 s more
    between two messages, so that the server does not drop a message.
- **The original client** sends opcode 1 from the chat input on the sight channel (`UICozeForm.cpp:988-1013`), for a
  face with Ctrl and a digit (`UICozeForm.cpp:1436`, the text `***<digit>`), and from the face menus
  (`UICozeForm.cpp:1777`, `UIStartForm.cpp:1193`). On the sight channel it refuses the same message twice in 1 s with a
  message of its own, filters the text (`CTextFilter::Filter`) and replaces `#21` with `#99`.

**Gaps**

- A message that the server drops, and a GM command that it refuses, give a system message 517. The client shows it in
  the System channel (see [System message (517)](#system-message-517)), but it does not hold the message back.
- Our sender does not filter the text and has no repeat check. The server has the `say_interval` check.
- A character with no GBK code goes out as `?` (`PacketWriter.cs:61`).

---

## Local message (501)

**Type**

- S→C from the game server, opcode 501 (`CMD_MC_SAY`). Reader: `SayNotice` (`Messages/Chat/SayNotice.cs`) through
  `SayNoticeDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/SayNoticeDecoder.cs`).

**Payload**

- `u32` world id of the speaker, `string` text, then `u32` colour. The colour is not always there: the reader reads
  it only when 4 bytes remain after the text. Confirmed against `SC_Say` (`PacketCmd_SC.cpp:476-486`), which reads
  the colour each time.

**Server**

- `CharacterPrl.cpp:377-382`: a message of opcode 1 that passes the checks of the gate and the game server (see
  [Say (1)](#say-1)). The world id is the world id of the character that got the packet, the text is the sequence as
  the client wrote it, and the colour is `chatColour` of the character, which the game server reads from the
  database (`GameDB.cpp:453`). `NotiChgToEyeshot` sends it to each character in view, the speaker too.
- `CharacterSuperCmd.cpp:1285-1292` (`NPC_PrivateTalk`): the world id of an NPC and a text, with no colour, to one
  player. Its only caller is `HandleHelp` (`CharacterSuperCmd.cpp:1295-1379`), and the `/?` branch that calls
  `HandleHelp` is commented out (`CharacterPrl.cpp:359-363`). So this build does not send it.
- `Addons/packet.lua:31-37` (`CharSay`): the world id of a character and a text, with no colour, to one player. Its
  only caller is `Say` (`calculate/functions.lua:6761-6775`), which sends to each player of the map copy. No script
  calls `Say`.

**Client**

- `SayNoticeDecoder` returns `MoodShownEvent(SpeakerWorldId, Mood)` when the full text is `***0` to `***50` (a mood,
  see the original client below). Else it returns `LocalMessageReceivedEvent(SpeakerWorldId, Text)`, with each `#99` of
  the text read as `#21`.
- `WorldScene` finds the speaker by world id in the characters in view: the owner name for a ship, else the name. A
  message of a speaker that is not in view is dropped. `ChatLog.Add` keeps the last 200 messages of each channel. The
  chat panel shows the message as `[Local] <name>: <text>`, with the markup of the text as typed and each line break
  as one space.
- **The original client** finds the speaker with `GetCharacter` (`NetProtocol.cpp:1324-1338`). `OnSightMsg`
  (`UICozeForm.cpp:574-616`) drops a message of a blocked player, shows a mood code `***0` to `***50` as a face over
  the speaker, replaces `#99` with `#21` in the text (`UICozeForm.cpp:596-598`, `ReplaceSpecialFace` at `:797-806`),
  filters the text, and adds it to the sight channel and to the speech bubble of the speaker.

**Gaps**

- The bridge drops the colour. The chat panel shows each Local message in `data.chat.local`.
- The client has no mood face yet. Nothing subscribes to `MoodShownEvent`.

---

## Channel say (6401, 6402, 6404, 6405)

**Type**

- C→S, through the gate to the group server: Trade 6401 (`CMD_CP_SAY2TRADE`), World 6402 (`CMD_CP_SAY2ALL`), Party
  6404 (`CMD_CP_SAY2TEM`) and Guild 6405 (`CMD_CP_SAY2GUD`). Writers: `TradeSayRequest`, `WorldSayRequest`,
  `PartySayRequest` and `GuildSayRequest` (`Messages/Chat/<Channel>SayRequest.cs`) through `SendTradeMessageEncoder`,
  `SendWorldMessageEncoder`, `SendPartyMessageEncoder` and `SendGuildMessageEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/Send<Channel>MessageEncoder.cs`).

**Payload**

- `string` text, nothing else. Confirmed against the client sends (`NetPkChat.cpp:43-90`, `CS_Say2Trade`, `CS_Say2All`,
  `CS_Say2Team`, `CS_Say2Guild`, one `WriteString` each) and the group server readers (`GroupServerAppChat.cpp:128`,
  `:195`, `:431`, `:475`, one `ReadString` each).

**Server**

- The gate (`ToClient.cpp:618-645`) sends each 64xx packet on to the group server. When the `Chaos` section of
  `GateServer.cfg` is on and the player is on its map, it drops 6401, 6402 and 6405 (not 6404) and sends the system
  message 517 "Unable to chat in this map!".
- The group server checks, in this order. A system message is opcode 517 to the sender:
  - Each channel: a muted player (`IsEstop`) gets a system message ("You have been muted, please try again later！",
    `:99`, `:166`, `:421`, `:457`), and the message is dropped.
  - Trade (`CP_SAY2TRADE`, `:97-162`): a player who is not a GM and sends less than `TradeInterval` after the last
    Trade message gets "Do not spam!" (`:107-112`). A text of more than 200 bytes is dropped with no message
    (`:129`). Else 5401 goes at once to each player with a character in the world (`:130-151`). The fee branch to the
    game server after it (`:153-161`) is commented out, so Trade costs no gold in this build.
  - World (`CP_SAY2ALL`, `:164-228`): a player who is not a GM and sends less than `WorldInterval` after the last World
    message gets "Do not spam!" (`:174-179`). A text of more than 200 bytes is dropped with no message (`:196`). A GM
    gets 5402 at once to each player in the world (`:197-219`). For each other player the group server sends
    `CMD_PM_SAY2ALL` with the fee to the game server (`:221-227`). The game server (`GameAppNet.cpp:597-631`) takes
    the fee from the gold of the main character and sends a system message with the fee, or a system message (not
    enough gold) and no message. It answers with `CMD_MP_SAY2ALL`, and the group server sends 5402 to each player in
    the world (`MP_SAY2ALL`, `GroupServerAppChat.cpp:270-302`). The fee starts at 1000 and grows by 1000 for each World
    message less than 3 minutes after the last one, to at most 100000 (`:180-189`).
  - Party (`CP_SAY2TEM`, `:419-452`): a player with no party, or a text of more than 200 bytes, is dropped with no
    message (`:429-432`). Else 5404 goes to each member of the party, the sender too.
  - Guild (`CP_SAY2GUD`, `:455-497`): a player with no speak permission in the guild gets "You do not have permission
    to speak in guild." (`:464-470`). A player with no guild, or a text of more than 200 bytes, is dropped with no
    message (`:473-476`). Else 5405 goes to each member of the guild online, the sender too.
  - `server/GroupServer/GroupServer.cfg:40-44`: `WorldInterval` 60 s, `TradeInterval` 300 s, `WorldFee` 1000.
- The group server has no level check. The original client stops World and Trade below level 10 (see Client).

**Client**

- `SendPartyMessageCommand(Text)`, `SendGuildMessageCommand(Text)`, `SendWorldMessageCommand(Text)` and
  `SendTradeMessageCommand(Text)` (`src/OpenPKO.Client.Messages/Chat/Commands/`). No channel has the `#21` rule of Local:
  the encoders write the text as typed.
  - The game client: Enter in the chat input (`ChatPanel`, `src/OpenPKO.Client/Features/Chat/ChatPanel.cs`).
    `ChatLog.Submit` finds the send target: on the Party and Guild tabs the tab channel
    (`ChatTab.FixedTarget`), on All and System a prefix at position 0 (`*` World, `^` Trade, `!` Party with a party,
    `%` Guild with a guild) or else the send choice of the send channel button. The prefix does not go to the server.
    A text of only spaces after the prefix sends nothing. World and Trade below level 10 of the own character send
    nothing, keep the text and show the toast "World chat needs level 10". The input accepts at most 100 characters,
    the prefix included. `WorldScene` sends the command for `HudScreen.ChatSendRequested`.
  - `OpenPKO.Client.Cli`: the `say-party`, `say-guild`, `say-world` and `say-trade` steps. They do not wait for the
    `--say-interval` of the `say` step.
- **The original client** sends the four packets from the chat input (`UICozeForm.cpp:1016-1095`). It stops World and
  Trade below level 10 (`:1019`, `:1044`, the level of the character, also on a ship) and in the first 60 s after the
  login for a player who is not a GM (`:1025`, `:1050`), and it stops Party with no party (`:1071`). It filters the
  text (`CTextFilter::Filter`).

**Gaps**

- The client has no gap timer, no login wait, no gold check and no cost display. The server refuses a message with a
  system message ("Do not spam!", not enough gold), which shows in the System channel, and Up brings the text back.
- A refused Party message with no party, a Guild message with no guild and a text of more than 200 bytes get no
  message from the server. The client sends Party and Guild only with the membership, and the 100 characters keep a
  message in 200 bytes.
- A character with no GBK code goes out as `?` (`PacketWriter.cs:61`). The player pays the World fee for that message.

---

## Private say (6403)

**Type**

- C→S, through the gate to the group server, opcode 6403 (`CMD_CP_SAY2YOU`). Writer: `PrivateSayRequest`
  (`Messages/Chat/PrivateSayRequest.cs`) through `SendPrivateMessageEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/SendPrivateMessageEncoder.cs`).

**Payload**

- `string` target name, `string` text. Confirmed against `CS_Say2You` (`NetPkChat.cpp:67-74`, two `WriteString`) and
  `CP_SAY2YOU` (`GroupServerAppChat.cpp:376-379`, two `ReadString`).

**Server**

- The gate (`ToClient.cpp:618-645`) sends 6403 on to the group server. When the `Chaos` section of `GateServer.cfg` is
  on and the player is on its map, it drops 6403 and sends the system message 517 "Unable to chat in this map!".
- `CP_SAY2YOU` (`GroupServerAppChat.cpp:359-416`) checks, in this order. A system message is opcode 517 to the sender:
  - A muted player (`IsEstop`) gets "You have been muted, please try again later！" (`:361-365`).
  - A player who is not a GM and sends less than `ToYouInterval` after the last private message gets "Do not spam!"
    (`:368-373`). `server/GroupServer/GroupServer.cfg:42`: `ToYouInterval` 1 s.
  - A target name of more than 16 bytes, or a text of more than 200 bytes, is dropped with no message (`:376-379`).
    `ReadString` gives the length with no terminating zero (`Packet.cpp:504-519`).
  - A target that is not online gets "[<name>] is not online" (`:382-388`, `GP_GROUPSERVERAPPCHAT_CPP_00004`).
  - The own name as the target gets "You cannot send private messages to yourself." (`:389-393`).
  - A target that refuses private messages (`m_refuse_tome`, set by 6410) gets "Player [<name>] is currently
    rejecting private chat requests." (`:394-400`).
  - Else 5403 goes to the sender and to the target (see [Private message](#private-message-5403)).

**Client**

- `SendPrivateMessageCommand(TargetName, Text)` (`src/OpenPKO.Client.Messages/Chat/Commands/`). The encoder writes the
  text as typed, with no `#21` rule.
  - The game client: Enter in the chat input (`ChatPanel`, `src/OpenPKO.Client/Features/Chat/ChatPanel.cs`).
    `ChatLog.Submit` finds the send target: `@name text` at position 0 on each tab, or the player of the selected PM tab
    (`PrivateMessageChatTab.FixedTarget`). The name ends at the first space. The prefix and the name do not go to the
    server. `@name` with no text sends nothing. It selects the tab of that player when the tab exists, and it makes no
    tab. A name of more than 16 characters sends nothing. The input accepts at most 100 characters, the prefix and the
    name included. `WorldScene` sends the command for `HudScreen.ChatPrivateMessageSendRequested`. The client adds no message at the send: the own message shows when
    the server returns 5403.
  - `OpenPKO.Client.Cli`: the `pm <name> <text>` step. It does not wait for the `--say-interval` of the `say` step.
- **The original client** sends 6403 from the chat input (`UICozeForm.cpp:938-973`): `@name text`, a name of at most
  37 bytes, a level of at least 9 or a ship. It keeps `@name ` in the input after the send. It also sends 6403 with the
  text `{x}*` as a reply to a private message while the player hides the private channel (`UICozeForm.cpp:645-649`).

**Gaps**

- The client has no level rule and no gap timer. The server refuses with a system message, which shows in the System
  channel and on the All tab, and Up brings the text back.
- A name of 16 characters with 2-byte characters is more than 16 bytes. The server drops it with no message.
- The port never sends the `{x}*` text.

---

## Party message (5404)

**Type**

- S→C from the group server, opcode 5404 (`CMD_PC_SAY2TEM`). Reader: `PartySayNotice`
  (`Messages/Chat/PartySayNotice.cs`) through `PartySayNoticeDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/PartySayNoticeDecoder.cs`).

**Payload**

- `u32` character id of the sender, `string` text, `u32` colour. Confirmed against `CP_SAY2TEM`
  (`GroupServerAppChat.cpp:446-451`) and `PC_Say2Team` (`NetPkChat.cpp:237-244`).

**Server**

- `CP_SAY2TEM` (`GroupServerAppChat.cpp:419-452`): a Party say 6404 that passes the checks (see
  [Channel say](#channel-say-6401-6402-6404-6405)). The id is `m_chaid` of the sender (the database id of the
  character), and the colour is `m_chatColour` of the sender. It goes to each member of the party, the sender too.
  This is the only sender.

**Client**

- `PartySayNoticeDecoder` returns `PartyMessageReceivedEvent(SenderCharacterId, Text)`. The text is as it comes: `#21`
  and `#99` stay.
- `WorldScene` finds the name of the sender in the party member list (`PartyManager.FindName`): the name of a member,
  or the own name for the own id. A message of a sender that is not in the party is dropped. `ChatLog.Add` keeps the
  last 200 messages of the Party channel. The chat panel shows the message in `data.chat.party`, as
  `[Party] <name>: <text>` on the All tab and as `<name>: <text>` on the Party tab.
- **The original client** finds the name in the party list, or takes the own name for the own id, and drops a message
  of a sender that is not in the party (`CCozeForm::OnTeamMsg`, `UICozeForm.cpp:676-694`). It shows each Party message
  in its own colour `0xFF33FF00`.

**Gaps**

- The bridge drops the colour.
- Not confirmed on the testing server that the id of the packet is the id of the party member list.

---

## Private message (5403)

**Type**

- S→C from the group server, opcode 5403 (`CMD_PC_SAY2YOU`). Reader: `PrivateSayNotice`
  (`Messages/Chat/PrivateSayNotice.cs`) through `PrivateSayNoticeDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/PrivateSayNoticeDecoder.cs`).

**Payload**

- `string` sender name, `string` target name, `string` text, `u32` colour. Confirmed against `CP_SAY2YOU`
  (`GroupServerAppChat.cpp:404-408`) and `PC_Say2You` (`NetPkChat.cpp:227-236`).

**Server**

- `CP_SAY2YOU` (`GroupServerAppChat.cpp:401-413`): a private say 6403 that passes the checks (see
  [Private say](#private-say-6403)). The names are the names of the current characters of the sender and the target,
  and the colour is `m_chatColour` of the sender. It goes to the sender and to the target, so the sender gets the own
  message back. This is the only sender.

**Client**

- `PrivateSayNoticeDecoder` returns `PrivateMessageReceivedEvent(SenderName, TargetName, Text)`. The text is as it
  comes.
- `WorldScene` adds a `PrivateChatMessage(SenderName, TargetName, Text)` with `ChatLog.Add`, the add of each channel.
  `ChatLog` finds the other player of the message: the target name when the sender is the own character, and the
  sender name in each other case. A message from the own character to the own character has no other player and
  makes no tab. `ChatLog` keeps the last 200 messages of the PM channel for all players together. A message makes the tab of the other player when it does not exist, at the
  end of the tab row and not selected (`PrivateMessageChatTab`). The tab shows the older messages with that player that
  the channel still keeps. The tab gets the unread marker when the selected tab does not show the message.
- The chat panel shows the message in `data.chat.pm`: on the All tab as `[PM] <sender>: <text>`, or `[PM] To <target>:
  <text>` for the own message, and on the PM tab with no tag. A left click on the name puts `@<name> ` into the input.
- An incoming `{x}*` is a normal message.
- **The original client** (`CCozeForm::OnPrivateMsg`, `UICozeForm.cpp:618-653`) shows the own message with the target
  name and drops an own `{x}*`. It shows an incoming `{x}*` as a system message that the player does not receive
  private messages, and it answers `{x}*` when the player hides the private channel.

**Gaps**

- The bridge drops the colour.
- Messages in the lobby (before the world) have no subscriber and are dropped.

---

## Guild, World and Trade messages (5405, 5402, 5401)

**Type**

- S→C from the group server: Guild 5405 (`CMD_PC_SAY2GUD`), World 5402 (`CMD_PC_SAY2ALL`) and Trade 5401
  (`CMD_PC_SAY2TRADE`). Readers: `GuildSayNotice`, `WorldSayNotice` and `TradeSayNotice`
  (`Messages/Chat/<Channel>SayNotice.cs`) through `GuildSayNoticeDecoder`, `WorldSayNoticeDecoder` and
  `TradeSayNoticeDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/<Channel>SayNoticeDecoder.cs`).

**Payload**

- `string` sender name, `string` text, `u32` colour. Confirmed against the group server writers
  (`GroupServerAppChat.cpp:133-136`, `:200-203`, `:249-252`, `:287-290`, `:492-495`) and `PC_Say2Gud`, `PC_Say2All`,
  `PC_SAY2TRADE` (`NetPkChat.cpp:246-262`, `:283-291`).

**Server**

- Guild: `CP_SAY2GUD` (`GroupServerAppChat.cpp:455-497`) sends 5405 with the name of the sender to each member of the
  guild online, the sender too. This is the only sender.
- World: a GM message at once (`CP_SAY2ALL`, `:197-219`), and the message of each other player after the fee of the
  game server (`MP_SAY2ALL`, `:270-302`, with the name of the main character that the game server writes). Each goes to
  each player with a character in the world.
- Trade: `CP_SAY2TRADE` (`:130-151`) sends 5401 at once to each player in the world. `MP_SAY2TRADE` (`:230-268`) also
  sends 5401, but no sender in this build sends it the `CMD_MP_SAY2TRADE` that it reads, because the fee branch of
  `CP_SAY2TRADE` is commented out.
- In each case the colour is `m_chatColour` of the sender.

**Client**

- Each decoder returns `ChatMessageReceivedEvent(Channel, SenderName, Text)` with its channel. The text is as it comes.
- `WorldScene` adds the message to its channel (`ChatLog.Add`), which keeps the last 200 messages of each channel. The
  chat panel shows it in `data.chat.guild`, `data.chat.world` or `data.chat.trade`, with its tag (`[Guild]`, `[World]`,
  `[Trade]`) on the All tab. A Guild message also shows on the Guild tab, which shows while the guild id of the own
  character is not 0: from the map entry, then from each guild info 913 (see [guild.md](guild.md#guild-info-913)).
  No message gives a speech bubble.
- **The original client** shows each in its channel (`CCozeForm::OnGuildMsg`, `OnWorldMsg`, `OnTradeMsg`,
  `NetChat.cpp:43-58`).

**Gaps**

- The bridge drops the colour.
- Messages in the lobby (before the world) have no subscriber and are dropped.

---

## System message (517)

**Type**

- S→C from the game server, the gate and the group server, opcode 517 (`CMD_MC_SYSINFO`). Reader: `SystemInfo`
  (`Messages/Chat/SystemInfo.cs`) through `SystemInfoDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/SystemInfoDecoder.cs`).

**Payload**

- One sequence: `u16` length, the text and its terminating zero. The game server writes it with `WRITE_SEQ` and
  `strlen + 1` (`Character.cpp:2016-2017`), the gate and the group server with `WriteString` (`GateServer.cpp:357`,
  `ToClient.cpp:92`, `GroupServer/Player.cpp:279`). Both forms are the same bytes, so the reader reads one string.
  `Player.cpp:754-757` writes a `u32` character id after the text; the reader stops after the text. Confirmed against
  `SC_SysInfo` (`PacketCmd_SC.cpp:491-501`).

**Server**

- `CCharacter::SystemNotice` (`Character.cpp:2003-2019`): the game server and every script `SystemNotice(role,
  text)`. Examples: a refused chat message (see Say), a quest condition that fails ("Please ensure that you have a Medal
  of Honor", `MissionSdk.lua:783`), a full quest log for a random quest (`MissionSdk.lua:1704-1709`), an abandon during
  a trade (`Character.cpp:2209-2231`) and the script errors of `MissionProc`.
- Party messages (`CharacterCmd.cpp:1423`), duel results (`CharacterCmd.cpp:2594-2655`), world notices
  (`GameApp.cpp:1383`, `:1524`, `SubMap.cpp:236`), the gate (`ToClient.cpp:92`, `:522`, `:636`,
  `ToGameServer.cpp:454`) and the group server (`GroupServerApp.cpp:138`, `GroupServerAppServ.cpp:1422`,
  `Guild.cpp:76`).

**Client**

- `SystemInfoDecoder` returns `SystemMessageReceivedEvent(Text)`. `WorldScene` adds the text, as it comes (no
  localization), to the System channel (`ChatLog.Add`) and ends the wait of an option in the NPC dialog
  (`NpcDialog.StopWaiting`). It does not end the wait of a quest action, which waits for the first page of the NPC.
  The client shows no toast. `ChatLog` keeps the last 200 messages of the System channel, counted apart from the
  other channels. The chat panel shows each one in `data.chat.system`: as `[System] <text>` on the All tab, and as
  `<text>` on the System tab.
- **The original client** shows the text in the system channel of the chat window (`NetSysInfo`,
  `NetProtocol.cpp:1312-1317`).

**Gaps**

- Messages in the lobby (before the world) have no subscriber and are dropped.

---

## Screen notice (860)

**Type**

- S→C from the game server, opcode 860 (`CMD_MC_BICKER_NOTICE`). Reader: `ScreenNotice`
  (`Messages/Chat/ScreenNotice.cs`) through `ScreenNoticeDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Chat/ScreenNoticeDecoder.cs`).

**Payload**

- One `string`. Confirmed against `CCharacter::BickerNotice` (`Character.cpp:1967-1982`) and `SC_BickerNotice`
  (`PacketCmd_SC.cpp:523-529`).

**Server**

- The scripts `BickerNotice(role, text)`: quest results ("Quest slots are all taken. accept quest failed!",
  "Inventory space insufficient, ...", "Quest[name]has failed, ...", "Quest[name]Successfully completed delivery!",
  `MissionSdk.lua:1373-1541`, `:1791`, `:2013`, `:3742`), shops and ship loads (`NpcSdk.lua:1067-1344`), item, skill and
  forge scripts (`calculate/*.lua`).
- The game server: ship building (`CharBoat.cpp`) and the sites in `Character.cpp`, `CharacterCmd.cpp`,
  `CharacterPrl.cpp`, `GameAppNet.cpp` and `NpcScript.cpp` (42 calls).

**Client**

- `ScreenNoticeDecoder` returns `ScreenNoticeReceivedEvent(Text)`. `WorldScene` shows the text as a `Toast`, as it
  comes, adds it to the System channel as a system message does (see [System message (517)](#system-message-517)), and
  ends the wait of an option in the NPC dialog.
- **The original client** shows the text in the middle of the screen (`NetBickerInfo`, `NetProtocol.cpp:1302-1305`).

**Gaps**

- The server text is English and is not localized.

---

## Guild notice (5417)

**Type**

- S→C from the group server, opcode 5417 (`CMD_PC_GUILDNOTICE`). Reader: `GuildNotice`
  (`Messages/Chat/GuildNotice.cs`) through `GuildNoticeDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/GuildNoticeDecoder.cs`).

**Payload**

- One `string`. Confirmed against `GroupServerApp::MP_GUILDNOTICE` (`GroupServerAppChat.cpp:308-344`, one
  `WriteString`) and `SC_GuildInfo` (`PacketCmd_SC.cpp:505-513`, one `ReadSequence`).

**Server**

- The game server sends `CMD_MP_GUILDNOTICE` with the guild id and a text to the group server
  (`CGameApp::GuildNotice`, `GameApp.cpp:1482-1492`). The group server sends 5417 to each player online in that guild
  (`GroupServerAppChat.cpp:308-344`). A guild id of 0 sends nothing. The three callers, all in `GameDB.cpp`:
  - `CTableGuild::Approve` (`:4924`): "<name> has been accepted to the guild!".
  - `CTableGuild::Leave` (`:5151`): "<name> has left the guild!".
  - `CTableGuild::Motto` (`:5311`): "Guild Motto: <motto>".

**Client**

- `GuildNoticeDecoder` returns `SystemMessageReceivedEvent(Text)`, the event of a system message. The client shows it
  as a system message (see [System message (517)](#system-message-517)), and it also ends the wait of an option in the
  NPC dialog.
- **The original client** shows the text in the system channel with its own colour (`SC_GuildInfo` sets
  `GuildSysInfo`, and `CCozeForm::OnSystemMsg`, `UICozeForm.cpp:703-712`, uses `0xFF00FFFF` for it).

**Gaps**

- A guild notice has the look of each other system message. The client does not show it in the guild colour of the
  original.
- Messages in the lobby (before the world) have no subscriber and are dropped.

---

## Broadcast (5400)

**Type**

- S→C from the group server, opcode 5400 (`CMD_PC_GM1SAY`). Reader: `Broadcast` (`Messages/Chat/Broadcast.cs`)
  through `BroadcastDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/BroadcastDecoder.cs`).

**Payload**

- Two `string`s: the sender name, then the text. Confirmed against `GroupServerApp::CP_GM1SAY`
  (`GroupServerAppChat.cpp:9-50`, two `WriteString`) and `PC_GM1SAY` (`NetPkChat.cpp:264-271`, two `ReadString`).

**Server**

- The group server sends 5400 to each player with a character in the world (`m_currcha >= 0`,
  `GroupServerAppChat.cpp:36-50`). It drops a text of more than 500 bytes (`:14`).
- From a game server: `CGameApp::GMNotice` (`GameApp.cpp:1507-1515`) sends `CMD_MP_GM1SAY` to the group server
  (`GroupServerAppServ.cpp:260-262`). The sender name is then empty. The callers are the Lua `GMNotice`
  (`Expand.h:3262`) at 14 places: Chaos Argent (`garner2/ctrl.lua`, 8), Dream Island (`DreamIsland/ctrl.lua:55`,
  `:63`, `:71` with boss coordinates, and `DreamIsland/hook.lua:7`), the rebirth text (`calculate/forge.lua:6870`) and
  the GM chat command `/shout <text>` (`Addons/chathandler.lua:91-95`, GM level 99).
- From a GM client: `CMD_CP_GM1SAY` 6400 (`GroupServerAppServ.cpp:457-458`). The sender name is then the GM name. A
  player who is not a GM gets a system message and no broadcast. The port does not send 6400.

**Client**

- `BroadcastDecoder` returns `BroadcastReceivedEvent(Text)`. `WorldScene` calls `HudScreen.ShowBroadcast`, and
  `BroadcastBox` (`src/OpenPKO.Client/Features/Chat/BroadcastBox.cs`) shows the text below the scroll line for 120 s. A
  line break shows as a space, and an emoticon code shows as text. A new broadcast replaces the text, starts the
  120 s again and opens a box that the player closed. The box keeps its text and its time through a map change. While
  it shows, the HUD puts the zone banner and the toast 8 px below its bottom edge. The text does not go to chat.
- **The original client** puts a prefix (`g_oLangRec.GetString(507)`) before the text and shows it in the notice box at
  the top of the screen (`CCozeForm::OnPublishMsg`, `UICozeForm.cpp:720-725`).

**Gaps**

- The sender name is dropped.
- The prefix of the original is not shown.
- A broadcast in the lobby has no subscriber and is dropped. The server sends it only to a player in the world.

---

## Scroll text (5411)

**Type**

- S→C from the group server, opcode 5411 (`CMD_PC_GM1SAY1`). Reader: `ScrollText` (`Messages/Chat/ScrollText.cs`)
  through `ScrollTextDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/ScrollTextDecoder.cs`).

**Payload**

- `string` text, `i32` count, `u32` colour. Confirmed against `GroupServerApp::CP_GM1SAY1`
  (`GroupServerAppChat.cpp:55-96`) and `PC_GM1SAY1` (`NetPkChat.cpp:273-281`).

**Server**

- The group server sends 5411 to each player with a character in the world (`GroupServerAppChat.cpp:81-95`). It drops
  a text of more than 500 bytes (`:61`).
- From a game server: `CGameApp::ScrollNotice` (`GameApp.cpp:1495-1505`) sends `CMD_MP_GM1SAY1` with the count and the
  colour (`GroupServerAppServ.cpp:257-259`). The default colour is `0xFFFFFF00`. The callers:
  - The GM command `&scroll <text>` (`CharacterSuperCmd.cpp:1080-1082`): count 2.
  - A new guild (`Guild.cpp:110-114`): "Player [name] has founded [guild] guild. All Pirates may now apply!", count 2.
  - The Lua `ScrollNotice(text, count, colour)` (`Expand.h:3233`): the Admiral Cloak text
    (`calculate/ItemEffect.lua:7602`) and a shop purchase (`shop/init.lua:296`), each count 1 and colour `0xFFF6E58D`.
- From a GM client: `CMD_CP_GM1SAY1` 6411 (`GroupServerAppServ.cpp:460-461`). The count is then 1. The port does not
  send 6411.

**Client**

- `ScrollTextDecoder` returns `ScrollTextReceivedEvent(Text, Count)`. `WorldScene` calls `HudScreen.AddScrollText`.
  `ScrollLine` (`src/OpenPKO.Client/Features/Chat/ScrollLine.cs`) moves the text from right to left through the plate at
  the top centre of the screen, the number of times that the count gives, at 18 characters each second. A new text
  waits in `ScrollTextQueue` (`src/OpenPKO.Client/Features/Chat/ScrollTextQueue.cs`). The queue holds 5 texts that wait
  and drops a text that arrives after that. A count below 1 or an empty text moves nothing. At a map change
  (`WorldScene.ResetWorldState`) the line stops and drops the texts that wait. The text does not go to chat.
- **The original client** shows the text in the colour of the server (`CGameApp::ShowNotify1`,
  `GameAppInterface.cpp:1010-1027`). A new text replaces the text in motion. A count of 0 shows nothing
  (`UIFont.cpp:386`).

**Gaps**

- The colour is dropped. Each sender in the reference sends yellow, so no text loses a meaning.
- A scroll text in the lobby has no subscriber and is dropped. The server sends it only to a player in the world.

---

## Popup notice (568)

**Type**

- S→C from the game server, opcode 568 (`CMD_MC_POPUP_NOTICE`). Reader: `PopupNotice`
  (`Messages/Chat/PopupNotice.cs`) through `PopupNoticeDecoder` (`src/OpenPKO.Client.LegacyBridge/Chat/PopupNoticeDecoder.cs`).

**Payload**

- One `string`. Confirmed against `CCharacter::PopupNotice` (`Character.cpp:2022-2038`, at most 249 bytes) and
  `SC_PopupNotice` (`PacketCmd_SC.cpp:515-521`).

**Server**

- `CCharacter::PopupNotice` sends to the character itself. The game server callers:
  - A wrong second password for the item mall and the pin request (`CharacterPrl.cpp:1161`, `:1493`,
    `Character.cpp:7653`): "incorrect 2nd password".
  - Level 8 rules: volunteer (`CharacterCmd.cpp:3497`) and the volunteer party request (`CharacterPrl.cpp:1335`).
  - The item mall: a full temporary bag (`CharTrade.cpp:2404`) and a platinum membership result (`:2929`, `:2958`).
  - The play time rest texts (`GameAppNet.cpp:780`, `:805`, `:830`, `:855`).
- The Lua binding `PopupNotice(role, text)` (`CharScript.cpp:5987-6004`) calls the same function, but the scripts of
  the reference server replace it. `initial.lua:207-215` sets a Lua `PopupNotice` that writes the text with opcode
  503 (`CMD_MC_MAPCRASH`), not 568. So each Lua popup notice, for example "Inventory is locked."
  (`calculate/ItemEffect.lua:572`) or the shop texts (`shop/init.lua:93-290`), comes as 503. The original client shows
  503 in the same message box (`SC_MapCrash`, `PacketCmd_SC.cpp:2480-2488`).

**Client**

- `PopupNoticeDecoder` returns `PopupNoticeReceivedEvent(Text)`. `WorldScene` calls `HudScreen.ShowPopupNotice`, and
  `NoticePopup` (`src/OpenPKO.Client/Features/Chat/NoticePopup.cs`), a `MessagePopup` that is not modal, opens at the
  screen centre with the title "Notice" and an OK button. The player can drag it by its title bar. `\n` breaks the
  line. The width is the longest line plus 40 px, from 320 to 480 px. A new popup notice replaces the text in the open
  popup. OK, Enter or Esc closes it, and the Enter that closes it does not give focus to the chat input. The text does
  not go to chat.
- **The original client** opens a modal message box (`g_pGameApp->MsgBox`), one more box for each notice.

**Gaps**

- 503 is not decoded, so the Lua popup notices of the reference server do not show.
- A popup notice in the lobby has no subscriber and is dropped.
