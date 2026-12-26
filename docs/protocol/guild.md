# Guild packets

`Messages/` is short for `src/OpenPKO.Legacy.Protocol/Messages/`. `GroupServer/` is `sources/Server/GroupServer/src/` and
`GameServer/` is `sources/Server/GameServer/src/`. The client files (`NetPkGuild.cpp`, `NetGuild.cpp`,
`UIGuildMgr.cpp`) are under `sources/Client/src/`.

## Guild info (913)

**Type**

- S→C from the game server, opcode 913 (`CMD_MC_GUILD_INFO`). Reader: `GuildInfo` (`Messages/Guild/GuildInfo.cs`)
  through `GuildInfoDecoder` (`src/OpenPKO.Client.LegacyBridge/Guild/GuildInfoDecoder.cs`).

**Payload**

- `u32` world id of the character, `i32` guild id, `string` guild name, `string` guild motto, `i32` guild permission.
  Confirmed against `CCharacter::SyncGuildInfo` (`Character.cpp:6691-6701`) and `MC_GUILD_INFO`
  (`NetPkGuild.cpp:323-332`).

**Server**

- `CCharacter::SyncGuildInfo` sends the packet to each character in view, the character too (`NotiChgToEyeshot`). The
  world id is `GetID()` of the character, which for a player is also its character id (see
  [party.md](party.md)). The guild id is the stored guild id, not the id that `GetValidGuildID` gives. The callers:
  - A new guild (`Guild::cmd_CreateGuild`, `Guild.cpp:92-96`): the new guild id and name, the highest permission.
  - An approved application (`CMD_MM_GUILD_APPROVE`, `GameAppNet.cpp:1563-1578`): the guild id, the name and the motto.
  - A leave (`CTableGuild::Leave`, `GameDB.cpp:5151-5156`): guild id 0 and empty texts.
  - A kick (`CMD_MM_GUILD_KICK`, `GameAppNet.cpp:1544-1561`): guild id 0 and empty texts, with a system message.
  - A disband (`CMD_MM_GUILD_DISBAND`, `GameAppNet.cpp:1501-1541`): guild id 0 and empty texts for each member online,
    with a system message.
  - A new motto (`CMD_MM_GUILD_MOTTO`, `GameAppNet.cpp:1464-1499`) and the guild data from the group server
    (`CGameApp::ProcessGuildMsg`, `GameAppNet.cpp:991-1007`): the same guild id with a new name or motto.

**Client**

- `GuildInfoDecoder` returns `CharacterGuildChangedEvent(WorldId, GuildId, GuildName, GuildMotto, GuildPermission)`.
- `WorldScene` changes the guild of the character with that world id in view (`Character.ChangeGuild`), so its
  nameplate shows the new guild name, and the guild leader mark when the guild id is not 0 and the permission has the
  Leader mark bit (8192, `CharacterState.HasGuildLeaderMark`). For the own character it also changes the own launched
  ship, the HUD player state, the Guild tab of the chat panel (`ChatLog.ChangeGuild`, a tab while the guild id is not
  0, see [chat.md](chat.md#guild-world-and-trade-messages-5405-5402-5401)) and the motto in the guild window
  (`HudScreen.ChangeGuildMotto`).
- **The original client** (`NetMC_GUILD_INFO`, `NetGuild.cpp:279-334`): for the own character it changes the guild of
  the character and of each own ship, and the motto in the guild window. For another character it finds the character
  in the scene by character id and changes its guild.

**Gaps**

- The permission of the own character in this packet is not the source of the own permission. After an approval or a
  permission change the server sends an old value here, and the new value only in
  [5030](#guild-member-list-5030) and [5031](#guild-member-permission-5031).
- The ship of another player in view keeps its old guild name and guild leader mark until it appears again. The packet
  names the character, not the ship.
- An event that arrives while the player is not standing in the world (during a map load) is dropped. The next map
  entry gives the guild id again.

## Guild member list (5030)

**Type**

- S→C from the group server, opcode 5030 (`CMD_PC_GUILD`). The first byte is a sub-type
  (`NetCommand.h:824-829`). Readers in `Messages/Guild/`: `GuildMemberStart` (start), `GuildMemberAdd` (add),
  `GuildMemberChange` (delete, online, offline), `GuildMemberStop` (stop), with the row `GuildMemberInfo` and the
  header `GuildHeader`. Decoder: `GuildMemberDecoder` (`src/OpenPKO.Client.LegacyBridge/Guild/GuildMemberDecoder.cs`).

**Payload**

- `u8` sub-type: 1 start, 2 add, 3 delete, 4 online, 5 offline, 6 stop.
- A row: `u8` online (0 or 1), `u32` character id, `string` name, `string` motto of the character, `string` job,
  `i16` level, `u16` icon, `u32` guild permission.
- Start (1): if the page index is 0 and the packet has bytes before the tail: `i32` guild id, `string` guild name,
  `u32` leader character id. Then the rows. Then the tail: `i32` page index, `u8` row count. A page has 20 rows at
  most. A page with fewer than 20 rows is the last page. Our reader reads the tail first, as the original client does
  (`ReverseReadChar`, `ReverseReadLong`).
- Start with no guild: `01 00000000 00`, the sub-type, page index 0 and 0 rows, with no header. Pinned on a capture
  from the testing server (2026-12-02, a character with no guild).
- The start with two members, the add of an approved applicant, the delete after a kick and the
  [5031](#guild-member-permission-5031) are pinned on captures from the testing server (2026-12-03, `GuildMemberTests`).
  The approved applicant gets permission 1 (Speak) in the add row.
- Add (2): one row.
- Delete (3), online (4), offline (5): `u32` character id.
- Stop (6): no fields.

**Server**

- Start, at the first map entry after the login: `GroupServerApp::PC_GULD_INIT` (`GroupServer/GroupServerAppGuld.cpp:6-27`,
  called at `GroupServer/GroupServerAppServ.cpp:1541`) calls `TBLGuilds::InitGuildMember` with mode 0
  (`GroupServer/DBConnect.cpp:1225`), which sends to the character only:
  - No guild (`DBConnect.cpp:1229-1238`): page index 0 and 0 rows.
  - A guild (`DBConnect.cpp:1297-1378`): the members from the database in pages of 20, the header in the first page.
    A full page is sent at `DBConnect.cpp:1356-1359`, the last page at `DBConnect.cpp:1375-1378`. When the number of
    members is a multiple of 20, the last page has 0 rows.
  - The server does not send the list again at a map change.
- Start, at an approval: `GroupServerApp::MP_GUILD_APPROVE` (`GroupServerAppGuld.cpp:62-81`) calls `InitGuildMember`
  with mode 1. The approved character gets a start as above, if it is online.
- Start, at a new guild: `GroupServerApp::MP_GUILD_CREATE` (`GroupServerAppGuld.cpp:28-61`, send at 43-60) sends to the
  maker one page: the header, one row with the maker online and each permission bit (`emGldPermMax`), page index 0,
  row count 1.
- Add: `InitGuildMember` mode 1 (`DBConnect.cpp:1283-1287`) sends the row of the approved character to each online
  member, the approved character too (`DBConnect.cpp:1383`).
- Online: `InitGuildMember` mode 0 (`DBConnect.cpp:1283`, `1289-1290`) sends the character id of the character that
  logs in to each online member, the character too (`DBConnect.cpp:1383`).
- Offline: `Player::EndPlay` (`GroupServer/Player.cpp:84`, send at `Player.cpp:114-116`) sends the character id to each
  other member, but not when the guild has more than 300 members.
- Delete: a kick (`GroupServerApp::MP_GUILD_KICK`, `GroupServerAppGuld.cpp:110-121`) and a leave
  (`GroupServerApp::MP_GUILD_LEAVE`, `GroupServerAppGuld.cpp:148-159`) send the character id of the character that
  went out to each member that stays.
- Stop: the kicked character, if online (`GroupServerAppGuld.cpp:102-104`), the character that leaves
  (`GroupServerAppGuld.cpp:140-142`), each member at a disband (`GroupServer/GroupServerAppGuld.cpp:178-192`), and each
  member when the disband timer of a guild ends (`ChkGuild::Process`, `GroupServer/Guild.cpp:106`).

**Client**

- Start: `GuildMemberDecoder` returns `GuildMemberPageReceivedEvent(PageIndex, Header, Members, IsLastPage)`. `WorldScene`
  gives it to `GuildMemberList.ReceivePage` (`src/OpenPKO.Client/Features/Guild/GuildMemberList.cs`). Page index 0 starts
  a new list. The list changes only when the last page arrives, and then the guild window shows it again. A start with
  no guild gives an empty list.
- Add: `GuildMemberAddedEvent(Member)`. `GuildMemberList.Add` adds the member, and ignores a member that is in the
  list.
- Delete: `GuildMemberRemovedEvent(CharacterId)`. `GuildMemberList.Remove` removes the member.
- Online and offline: `GuildMemberOnlineChangedEvent(CharacterId, IsOnline)`. `GuildMemberList.ChangeOnline` changes
  the online state of the member. No chat message.
- Stop: `GuildStoppedEvent`. `WorldScene.StopGuild` empties the list and closes the guild window.
- `WorldScene` handles each event also during a map load: the drain of the connection pauses during the load and the
  events wait in the queue. The list lives as long as `WorldScene`, so it stays through a map change and goes at the
  return to character select, a logout or a lost connection.
- The guild window (`GuildWindow`) shows the number of rows as the number of members, the online state of each member
  with an online indicator, and the leader (the row with the leader character id of the header) with a crown.
- **The original client** (`PC_GUILD`, `NetPkGuild.cpp:128-235`): start keeps the rows in `g_vecGuildInfo` and makes
  the list when the number of rows is `20 * page index + row count` of the page with fewer than 20 rows
  (`NetPC_GUILD_START_BEGIN`, `NetPC_GUILD_START`, `NetPC_GUILD_START_END`, `NetGuild.cpp:132-202`). Add ignores a
  member that is in the list (`NetGuild.cpp:204`). Online and offline change the colour of the member in the guild
  list of the chat (`NetGuild.cpp:84-130`), with no chat message. Stop removes the guild data (`NetGuild.cpp:263`).

**Gaps**

- The motto of the character and the icon of each row are read and dropped.
- The header of a first page with 0 rows is read and dropped. The server sends it only for a guild with no member in
  the database.
- A page with a page index above 0 that comes with no page 0 before it is dropped.

## Guild member permission (5031)

**Type**

- S→C from the group server, opcode 5031 (`CMD_PC_GUILD_PERM`). Reader: `GuildMemberPermission`
  (`Messages/Guild/GuildMemberPermission.cs`) through `GuildMemberPermissionDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildMemberPermissionDecoder.cs`).

**Payload**

- `u32` character id, `u32` guild permission.

**Server**

- `GroupServerApp` at `CMD_MP_GUILD_PERM` (`GroupServer/GroupServerAppServ.cpp:380-419`, write at 404): the game server
  sends the new permission of a member after a permission change (413). The group server changes the permission of
  that member and sends the packet to each online member of the guild of the sender, the sender too (send at 418).
  This is the only send site.

**Client**

- `GuildMemberPermissionDecoder` returns `GuildMemberPermissionChangedEvent(CharacterId, Permission)`.
  `GuildMemberList.ChangePermission` changes the permission of the member. The guild window shows it again: a change
  of the own row changes the available actions, and a change of the member in the permission editor changes its
  saved permission. See [413](#guild-permission-413).
- **The original client** (`PC_GUILD_PERM`, `NetPkGuild.cpp:112-117`): `NetPC_GUILD_UPDATEPERM` (`NetGuild.cpp:105`)
  changes the permission of the member if it is in the list.

**Gaps**

- None.

## Guild applicant list request (404)

**Type**

- C→S to the game server, opcode 404 (`CMD_CM_GUILD_LISTTRYPLAYER`). Writer: `GuildApplicantsRequest`
  (`Messages/Guild/GuildApplicantsRequest.cs`) through `ListGuildApplicantsEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ListGuildApplicantsEncoder.cs`).

**Payload**

- No fields.

**Server**

- `CCharacter` at `CMD_CM_GUILD_LISTTRYPLAYER` (`GameServer/CharacterPrl.cpp:777-781`) calls
  `Guild::cmd_GuildListTryPlayer` (`GameServer/Guild.cpp:158-162`), which calls `CTableGuild::ListTryPlayer`
  (`GameServer/GameDB.cpp:4710`). The server checks no permission. It answers with [904](#guild-applicant-list-904),
  or with nothing when the character has no guild or the guild query fails (`GameDB.cpp:4714-4735`).

**Client**

- The key Alt+C, as in the original client (input action `guild_window`), and the guild button of the window bar, in
  `WorldScene.ToggleGuildWindow`: when the guild window is open, it closes it. When the guild id of the own character is not 0, it sends
  `ListGuildApplicantsCommand`, and the window opens when 904 arrives. When the guild id is 0, it writes the system
  message "You are not in a guild" (`guild.not-in-guild`) and sends nothing.
- **The original client** (`CM_GUILD_LISTTRYPLAYER`, `NetPkGuild.cpp:72-77`): the guild form sends the request before
  it shows (`CUIGuildMgr::OnBeforeShow`, `UIGuildMgr.cpp:743-751`) and shows when 904 arrives. The key is Alt+C
  (`frmManage` in `manage.clu`). The guild buttons of the start form give the message box "You are not in a guild."
  when the guild id is 0 (`UIStartForm.cpp:931`, `UIStartForm.cpp:974`).

**Gaps**

- None.

## Guild applicant list (904)

**Type**

- S→C from the game server, opcode 904 (`CMD_MC_GUILD_LISTTRYPLAYER`). Reader: `GuildApplicants`
  (`Messages/Guild/GuildApplicants.cs`), with the row `GuildApplicantInfo`, through `GuildApplicantsDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildApplicantsDecoder.cs`).

**Payload**

- `i32` guild id, `string` guild name, `string` motto, `string` leader name, `i16` member count, `i16` maximum
  members, `i64` experience (high `u32` then low `u32`), `i32` disband time (always 0), `i32` guild level.
- Rows of: `u32` character id, `string` name, `string` job, `i16` level.
- The last `i32` of the packet is the row count. Our reader reads rows while more than 4 bytes are left, then checks
  the count. The original client reads it from the end (`ReverseReadLong`).

**Server**

- `CTableGuild::ListTryPlayer` (`GameServer/GameDB.cpp:4710`, write at `GameDB.cpp:4740-4811`), only as the answer to
  [404](#guild-applicant-list-request-404). The maximum is the `guild_num` setting (`g_Config.m_sGuildNum`). The rows
  are the characters with an application to the guild (`guild_stat=1`). A guild with no applicant gives the guild data
  and a row count of 0.

**Client**

- `GuildApplicantsDecoder` returns `GuildDetailsReceivedEvent(Guild, Applicants)`. `WorldScene` gives it to
  `HudScreen.ShowGuildWindow`, which opens the guild window, or fills it again when it is open. The guild details show the
  guild name, the leader name, the number of rows of the guild member list over the maximum, the online members, the
  level, the experience and the motto. The Applicants tab shows the rows. An approve or a reject sends 404 again, so the
  answer shows the applicant list of the server (see [405 and 406](#guild-approve-405-and-guild-reject-406)).
- **The original client** (`MC_GUILD_LISTTRYPLAYER`, `NetPkGuild.cpp:78-100`): `NetMC_LISTTRYPLAYER_BEGIN` keeps the
  guild data (`NetGuild.cpp:53-67`), `NetMC_LISTTRYPLAYER` adds each applicant (`NetGuild.cpp:74-81`), and
  `NetMC_LISTTRYPLAYER_END` shows the guild form (`NetGuild.cpp:69-72`).

**Gaps**

- The guild id, the member count and the disband time are read and dropped. The window counts the rows of the guild
  member list, as the spec asks.

## Guild create ask (901)

**Type**

- S→C from the game server, opcode 901 (`CMD_MC_GUILD_GETNAME`). Reader: `GuildCreateAskNotice`
  (`Messages/Guild/GuildCreateAskNotice.cs`) through `GuildCreateAskDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildCreateAskDecoder.cs`).

**Payload**

- No fields.

**Server**

- `Guild::lua_CreateGuild` (`GameServer/Guild.cpp:11-21`), the Lua function `CreateGuild` (`CharScript.cpp:3438`).
  The NPC scripts call it from a dialog option: `NpcScript01.lua:1911` and `NpcScript01.lua:5164` in
  `server/GameServer/resource/script/MisScript/`. The server sends the packet only when the flag `emGuildGetName` of
  the player is clear, and sets the flag. The answer [401](#guild-create-answer-401) clears it. While the flag is set,
  the option sends nothing.

**Client**

- `GuildCreateAskDecoder` returns `GuildNameRequestedEvent`. `WorldScene` calls `HudScreen.OpenGuildCreate`, which opens
  `GuildCreateWindow` with three empty fields: the guild name, the password and the password a second time.
- **The original client** (`MC_GUILD_GETNAME`, `NetPkGuild.cpp:9-13`): `NetMC_GUILD_GETNAME` (`NetGuild.cpp:27-30`)
  shows the form `CUIGuildApply`.

**Gaps**

- None.

## Guild create answer (401)

**Type**

- C→S to the game server, opcode 401 (`CMD_CM_GUILD_PUTNAME`). Writer: `GuildCreateAnswerRequest`
  (`Messages/Guild/GuildCreateAnswerRequest.cs`) through `GuildCreateAnswerEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildCreateAnswerEncoder.cs`).

**Payload**

- `u8` confirm (1 for create, 0 for cancel), `string` guild name, `string` password. A cancel sends 0 and two empty
  strings.

**Server**

- `CCharacter` at `CMD_CM_GUILD_PUTNAME` (`GameServer/CharacterPrl.cpp:751-765`). It checks the name with
  `Guild::IsValidGuildName` (`Guild.h:28-64`: letters, digits, the space and double-byte characters, not the full-width
  space) and refuses an apostrophe in the password. For a fault it sends the system message "Illegal character in Guild
  name!" (`GM_CHARACTERPRL_CPP_00006`). An empty name passes this check, so a cancel gets no message. Else it calls
  `Guild::cmd_CreateGuild` (`Guild.cpp:23-114`).
- `cmd_CreateGuild` does nothing when the flag `emGuildGetName` is clear. It clears the flag, then stops with no message
  for a cancel. It stops with a system message for a locked bag, a book read, a name of 0 or more than 16 bytes, a
  password of more than 16 bytes, and when the Lua check `AskGuildItem` fails (level, item, gold). `CTableGuild::Create`
  (`GameDB.cpp:4229-4250`) gives a system message when it cannot make the guild. A new guild sends [913](#guild-info-913) to the character in view, the system message "Guild
  created", a scroll text to each player, and a [5030](#guild-member-list-5030) start from the group server.

**Client**

- `GuildCreateWindow`: Create checks the three texts and, with no fault, closes and
  sends `CreateGuildCommand(GuildName, Password)`. A fault opens a message over the dialog and sends nothing: an empty
  name, a character that is not a letter, a digit, a space or a double-byte character, more than 16 bytes
  (`ServerText.CountBytes`: 1 byte for an ASCII character, 2 for each other character), an empty password, an
  apostrophe in the password, two different passwords, a password of more than 16 bytes. Create is disabled while
  a field is empty. Enter in a field does the same as Create.
- Cancel, Esc and each other close of the dialog (`HudScreen.CloseWindows` at a map change) send
  `CancelGuildCreateCommand` once.
- **The original client** (`CM_GUILD_PUTNAME`, `NetPkGuild.cpp:15-24`): `CUIGuildApply::OnConfirm`
  (`UIGuildApply.cpp:106-166`) checks the word filter, the name characters, an empty password and two equal
  passwords, then sends 1. Cancel and Esc send 0 (`UIGuildApply.cpp:98-112`). The password input stops at 8
  characters. The port uses the limit of the server, 16 bytes.

**Gaps**

- The client has no word filter (`CTextFilter`), so the server is the only check of the words in a name.
- A character that GBK does not have goes out as `?`, and the server refuses the name with its message.

## Guild list (902)

**Type**

- S→C from the game server, opcode 902 (`CMD_MC_LISTGUILD`). Reader: `GuildListPage`
  (`Messages/Guild/GuildListPage.cs`), with the row `GuildListEntry`, through `GuildListDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildListDecoder.cs`).

**Payload**

- Rows of: `i32` guild id, `string` guild name, `string` motto, `string` leader name, `i16` member count, `i64`
  experience (high `u32` then low `u32`).
- A packet with 20 rows ends with a `u8` count of 20. The last packet ends with an `i32` count of its rows, 0 to 19.
  The last byte of each packet is the row count. Our reader reads the count from the last byte, reads that many rows,
  and checks the count field of the expected size.

**Server**

- `CTableGuild::ListAll` (`GameServer/GameDB.cpp:4277`, write at `GameDB.cpp:4328-4362`) through
  `Guild::lua_ListAllGuild` and `Guild::cmd_ListAllGuild` (`Guild.cpp:116-124`), the Lua function `ListAllGuild`
  (`CharScript.cpp:3460`). The NPC script calls it from a dialog option (`NpcScript03.lua:1948`). The rows are
  each guild with a leader, in the order of the database. The server sends a packet for each 20 rows, then a last
  packet with the rest. A number of guilds that is a multiple of 20 gives a last packet with no rows.

**Client**

- `GuildListDecoder` returns `GuildListPageReceivedEvent(Guilds, IsLastPage)`. `WorldScene` gives each page to `GuildList`.
  The list is complete at the last page, and the first page after a complete list starts a new list.
  `HudScreen.ShowGuildList` then opens `GuildListWindow` with no row selected, sorted by members, largest guild first.
  A click on the heading Guild, Leader or Members sorts by that column (`GuildListOrder`).
- **The original client** (`MC_LISTGUILD`, `NetPkGuild.cpp:26-49`): reads the count with `ReverseReadChar`, adds each
  row, and at a count below 20 sorts the guilds by name and shows the list (`NetGuild.cpp:31-46`).

**Gaps**

- The experience is read and dropped. The guild list design has no experience column.

## Guild apply (402)

**Type**

- C→S to the game server, opcode 402 (`CMD_CM_GUILD_TRYFOR`). Writer: `GuildApplyRequest`
  (`Messages/Guild/GuildApplyRequest.cs`) through `ApplyToGuildEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ApplyToGuildEncoder.cs`).

**Payload**

- `i32` guild id.

**Server**

- `CCharacter` at `CMD_CM_GUILD_TRYFOR` (`GameServer/CharacterPrl.cpp:767-770`) calls `Guild::cmd_GuildTryFor`
  (`Guild.cpp:125-146`). A guild id of 0 or more than 199 gives a system message. The Lua check `AskJoinGuild` can stop
  it. `CTableGuild::TryFor` (`GameDB.cpp:4383-4471`) gives a system message when the player has a guild or the guild
  does not exist. With an application to a different guild, it sends [903](#guild-apply-confirm-ask-903) when the flag
  `emGuildReplaceOldTry` is clear, and sets the flag. With no application, `TryForConfirm` (`GameDB.cpp:4473`) writes
  the application and answers with a system message.

**Client**

- `GuildListWindow`: Apply sends `ApplyToGuildCommand(GuildId)` for the selected guild and keeps the window open. Apply
  is disabled while no row is selected. The window keeps the name of that guild for the question of 903.
- **The original client** (`CM_GUILD_TRYFOR`, `NetPkGuild.cpp:51-57`): `CUIGuildList::OnClickApply`
  (`UIGuildList.cpp:170-177`).

**Gaps**

- None.

## Guild apply confirm ask (903)

**Type**

- S→C from the game server, opcode 903 (`CMD_MC_GUILD_TRYFORCFM`). Reader: `GuildApplyConfirmAskNotice`
  (`Messages/Guild/GuildApplyConfirmAskNotice.cs`) through `GuildApplyConfirmAskDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildApplyConfirmAskDecoder.cs`).

**Payload**

- `string` name of the guild of the pending application.

**Server**

- `CTableGuild::TryFor` (`GameServer/GameDB.cpp:4459-4466`), only as an answer to [402](#guild-apply-402), when the
  player has an application to a different guild and the flag `emGuildReplaceOldTry` is clear.

**Client**

- `GuildApplyConfirmAskDecoder` returns `GuildApplicationPendingEvent(PendingGuildName)`.
  `HudScreen.ConfirmGuildApplication` opens the `ConfirmPopup` `GuildApplicationConfirmPopup` with the name of the
  pending guild and the name of the guild of the last Apply.
- **The original client** (`MC_GUILD_TRYFORCFM`, `NetPkGuild.cpp:59-62`): `CUIGuildList::OnMsgReplaceApply`
  (`UIGuildList.cpp:179-183`) shows a yes or no box with the name of the pending guild.

**Gaps**

- None.

## Guild apply confirm answer (403)

**Type**

- C→S to the game server, opcode 403 (`CMD_CM_GUILD_TRYFORCFM`). Writer: `GuildApplyConfirmAnswerRequest`
  (`Messages/Guild/GuildApplyConfirmAnswerRequest.cs`) through `GuildApplyConfirmAnswerEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildApplyConfirmAnswerEncoder.cs`).

**Payload**

- `u8` confirm, 1 for yes and 0 for no.

**Server**

- `CCharacter` at `CMD_CM_GUILD_TRYFORCFM` (`GameServer/CharacterPrl.cpp:772-775`) calls
  `Guild::cmd_GuildTryForComfirm` (`Guild.cpp:147-157`). When the flag `emGuildReplaceOldTry` is set, a 1 replaces
  the application through `TryForConfirm`, and each answer clears the flag. While the flag is set, a new
  [402](#guild-apply-402) to a different guild gives no packet and no message.

**Client**

- `GuildApplicationConfirmPopup`: Yes sends `ConfirmGuildApplicationCommand`, and No, Esc or a close sends
  `CancelGuildApplicationCommand`. `HudScreen.CloseWindows` answers no for an open question, so the flag of
  the server does not stay set.
- **The original client** (`CM_GUILD_TRYFORCFM`, `NetPkGuild.cpp:64-70`): `OnMsgReplaceApplySelectClick`
  (`UIGuildList.cpp:185-195`).

**Gaps**

- None.

## Guild approve (405) and guild reject (406)

**Type**

- C→S to the game server, opcode 405 (`CMD_CM_GUILD_APPROVE`) and opcode 406 (`CMD_CM_GUILD_REJECT`). Writers:
  `GuildApproveRequest` (`Messages/Guild/GuildApproveRequest.cs`) through `ApproveGuildApplicantEncoder`, and
  `GuildRejectRequest` (`Messages/Guild/GuildRejectRequest.cs`) through `RejectGuildApplicantEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/`).

**Payload**

- `u32` character id of the applicant.

**Server**

- Approve: `CCharacter` at `CMD_CM_GUILD_APPROVE` (`GameServer/CharacterPrl.cpp:782-786`) calls
  `Guild::cmd_GuildApprove` (`GameServer/Guild.cpp:163-167`), which calls `CTableGuild::Approve`
  (`GameServer/GameDB.cpp:4832-4927`):
  - No guild: no message (`GameDB.cpp:4834-4838`).
  - No Recruit bit (32) in the database row of the sender: "No guild management authority" (`GameDB.cpp:4859`). A
    query fault: "Guild application permission failed" (`GameDB.cpp:4853`).
  - A full guild (`member_total` not below the `guild_num` setting) or a character that is not an applicant of this
    guild: "Guild operaton failed, try later" (`GameDB.cpp:4882`, `4894`, `4901`).
  - Success: the applicant gets guild permission 1 (Speak). `CMD_MM_GUILD_APPROVE` (`GameDB.cpp:4906-4912`) goes to
    each game server: the applicant, if online, gets "Your application for guild [%s] was accepted" and
    [913](#guild-info-913) (`GameServer/GameAppNet.cpp:1563-1580`). `CMD_MP_GUILD_APPROVE` (`GameDB.cpp:4914-4917`)
    goes to the group server, which sends the [5030](#guild-member-list-5030) add to each online member and the 5030
    start to the applicant (`GroupServer/GroupServerAppGuld.cpp:62-81`). The guild notice "%s has been accepted to the
    guild!" goes to each online member as 5417 (`GameDB.cpp:4919-4924`).
- Reject: `CCharacter` at `CMD_CM_GUILD_REJECT` (`GameServer/CharacterPrl.cpp:787-791`) calls
  `Guild::cmd_GuildReject` (`Guild.cpp:168-172`), which calls `CTableGuild::Reject` (`GameDB.cpp:4928-5005`):
  - No guild: no message (`GameDB.cpp:4930-4933`).
  - No Recruit bit: "No access to guild management" (`GameDB.cpp:4954`). A query fault: "Guild Application rejection
    failed" (`GameDB.cpp:4948`).
  - Not an applicant of this guild: "Guild application failed, make sure cancelled or not" (`GameDB.cpp:4976`,
    `4987`, `4995`).
  - Success: `CMD_MM_GUILD_REJECT` (`GameDB.cpp:4999-5003`) goes to each game server: the applicant, if online, gets
    "Your application for guild [%s] was rejected" (`GameAppNet.cpp:1581-1595`). The sender gets no message.
- Neither handler answers with [904](#guild-applicant-list-904).

**Client**

- `GuildWindow`, Applicants tab: Approve and Reject show only when the own permission has the Recruit bit. They are
  disabled while no applicant is selected, and the tooltip says why. A click emits `ApproveRequested` or
  `RejectRequested` with the character id. `WorldScene.SendAndListGuildApplicants` sends
  `ApproveGuildApplicantCommand` or `RejectGuildApplicantCommand`, then `ListGuildApplicantsCommand` (404). The 904
  answer fills the open window again, so the applicant list shows the state of the server.
- **The original client** (`CM_GUILD_APPROVE`, `NetPkGuild.cpp:241-247`; `CM_GUILD_REJECT`, `NetPkGuild.cpp:249-255`):
  the recruit list of the guild form (`UIGuildMgr.cpp:463`, `UIGuildMgr.cpp:486`). It removes the row at once, also when
  the server refuses.

**Gaps**

- None.

## Guild kick (407)

**Type**

- C→S to the game server, opcode 407 (`CMD_CM_GUILD_KICK`). Writer: `GuildKickRequest`
  (`Messages/Guild/GuildKickRequest.cs`) through `KickGuildMemberEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/KickGuildMemberEncoder.cs`).

**Payload**

- `u32` character id of the member.

**Server**

- `CCharacter` at `CMD_CM_GUILD_KICK` (`GameServer/CharacterPrl.cpp:792-796`) calls `Guild::cmd_GuildKick`
  (`Guild.cpp:173-177`), which calls `CTableGuild::Kick` (`GameServer/GameDB.cpp:5006-5100`):
  - No guild: no message (`GameDB.cpp:5008-5011`).
  - No Kick bit (64) in the database row of the sender: "No access to guild management" (`GameDB.cpp:5032`). A query
    fault: "kick operation failed" (`GameDB.cpp:5026`).
  - The own character id: "Guild leader can not kick yourself" (`GameDB.cpp:5039`), for each sender.
  - The leader, an applicant or a character of a different guild: "Expel guild member failed" (`GameDB.cpp:5062`).
  - Success: `CMD_MM_GUILD_KICK` (`GameDB.cpp:5084-5088`) goes to each game server: the kicked character, if online,
    gets "You are being kick out of guild [%s]" and [913](#guild-info-913) with guild id 0
    (`GameServer/GameAppNet.cpp:1544-1562`). `CMD_MP_GUILD_KICK` (`GameDB.cpp:5090-5093`) goes to the group server,
    which sends the [5030](#guild-member-list-5030) stop to the kicked character and the 5030 delete to each other
    member (`GroupServer/GroupServerAppGuld.cpp:82-122`). [912](#guild-leave-notice-911-and-guild-kick-notice-912)
    goes to the sender (`GameDB.cpp:5095-5097`).

**Client**

- `GuildWindow`, Members tab: Kick shows only when the own permission has the Kick bit. It is disabled while no member
  is selected, on the own row and on the row of the leader, and the tooltip says why. A click opens `ConfirmPopup` with
  the name of the member. Confirm emits `KickRequested`, and `WorldScene` sends `KickGuildMemberCommand`.
- **The original client** (`CM_GUILD_KICK`, `NetPkGuild.cpp:257-263`): `CUIGuildMgr::_OnPassKick`
  (`UIGuildMgr.cpp:740`), after a yes or no box.

**Gaps**

- None.

## Guild leave (408)

**Type**

- C→S to the game server, opcode 408 (`CMD_CM_GUILD_LEAVE`). Writer: `GuildLeaveRequest`
  (`Messages/Guild/GuildLeaveRequest.cs`) through `LeaveGuildEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/LeaveGuildEncoder.cs`).

**Payload**

- No fields.

**Server**

- `CCharacter` at `CMD_CM_GUILD_LEAVE` (`GameServer/CharacterPrl.cpp:797-808`):
  - A map with no guild function: "Can not quit guild in this map" (`CharacterPrl.cpp:802`).
  - Then `Guild::cmd_GuildLeave` (`Guild.cpp:178-182`) calls `CTableGuild::Leave` (`GameServer/GameDB.cpp:5101-5168`).
    No guild: no message (`GameDB.cpp:5103-5106`). The leader or an applicant: "Leaving current guild failed, try
    later" (`GameDB.cpp:5126`, `5136`, `5144`).
  - Success: the guild notice "<name> has left the guild!" goes to each online member as 5417
    (`GameDB.cpp:5148-5151`). The character gets [913](#guild-info-913) with guild id 0 and "alredy left guild"
    (`GameDB.cpp:5153-5158`). `CMD_MP_GUILD_LEAVE` (`GameDB.cpp:5160-5162`) goes to the group server, which sends the
    [5030](#guild-member-list-5030) stop to the character and the 5030 delete to each other member
    (`GroupServer/GroupServerAppGuld.cpp:123-160`). [911](#guild-leave-notice-911-and-guild-kick-notice-912) goes to the
    character (`GameDB.cpp:5164-5166`).

**Client**

- `GuildWindow`: Leave guild shows when the own row is in the guild member list and is not the leader. A click opens
  `ConfirmPopup`. Confirm emits `LeaveRequested`, and `WorldScene` sends `LeaveGuildCommand`.
- **The original client** (`CM_GUILD_LEAVE`, `NetPkGuild.cpp:265-270`): `CUIGuildMgr::_OnClickLeave`
  (`UIGuildMgr.cpp:726`), after a yes or no box.

**Gaps**

- None.

## Guild disband (409)

**Type**

- C→S to the game server, opcode 409 (`CMD_CM_GUILD_DISBAND`). Writer: `GuildDisbandRequest`
  (`Messages/Guild/GuildDisbandRequest.cs`) through `DisbandGuildEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/DisbandGuildEncoder.cs`).

**Payload**

- `string` password.

**Server**

- `CCharacter` at `CMD_CM_GUILD_DISBAND` (`GameServer/CharacterPrl.cpp:809-818`) sends nothing and gives no message
  when the guild permission of the character in the game server has no Disband bit (4096), or when the password is
  empty or has an apostrophe (`CharacterPrl.cpp:811-813`). It does not check for the leader. Then
  `Guild::cmd_GuildDisband` (`Guild.cpp:183-187`) calls `CTableGuild::Disband` (`GameServer/GameDB.cpp:5169-5270`):
  - No guild: no message (`GameDB.cpp:5171-5174`).
  - A guild with a guild war rank: "One of member of Guild Wars, can not leave !" (`GameDB.cpp:5187`). A guild with a
    guild war bid: "Attend Guild Wars, can not leave !" (`GameDB.cpp:5204`). Query faults: `GameDB.cpp:5198`, `5212`.
  - The password is compared in SQL with the password of the create (`GameDB.cpp:5225-5227`). A wrong password:
    "Disband guild operation failed, try later" (`GameDB.cpp:5234`).
  - Success: `CMD_MP_GUILD_DISBAND` (`GameDB.cpp:5258-5260`) goes to the group server, which sends the
    [5030](#guild-member-list-5030) stop to each member (`GroupServer/GroupServerAppGuld.cpp:161-194`).
    `CMD_MM_GUILD_DISBAND` (`GameDB.cpp:5264-5267`) goes to each game server: each online member gets
    [913](#guild-info-913) with guild id 0 and "The guild leader disbanded the guild!"
    (`GameServer/GameAppNet.cpp:1501-1543`).

**Client**

- `GuildWindow`: Disband guild shows when the own permission has the Disband bit, also for a member that is not the
  leader. A click opens `TextPopup` with a secret field. `GuildWindow` refuses an empty password and a password with an
  apostrophe, and `MessagePopup` shows the fault. A password that passes emits `DisbandRequested`, and `WorldScene`
  sends `DisbandGuildCommand`.
- **The original client** (`CM_GUILD_DISBAND`, `NetPkGuild.cpp:272-278`): `CUIGuildMgr::_OnPassDismiss`
  (`UIGuildMgr.cpp:710-720`) sends only with a password that is not empty. The guild form gives Disband to the leader
  only.

**Gaps**

- None.

## Guild motto (410)

**Type**

- C→S to the game server, opcode 410 (`CMD_CM_GUILD_MOTTO`). Writer: `GuildMottoRequest`
  (`Messages/Guild/GuildMottoRequest.cs`) through `ChangeGuildMottoEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ChangeGuildMottoEncoder.cs`).

**Payload**

- `string` motto.

**Server**

- `CCharacter` at `CMD_CM_GUILD_MOTTO` (`GameServer/CharacterPrl.cpp:819-829`) sends nothing and gives no message
  when the motto has 50 bytes or more, has a character that is not an ASCII letter, an ASCII digit or a GBK double-byte
  character (`IsValidName`, `sources/Libraries/common/include/CommFunc.h:423-460`, which also refuses the full-width
  space), has an apostrophe, or when the guild permission of the character in the game server has no Motto bit (128).
  An empty motto passes.
- Then `Guild::cmd_GuildMotto` (`Guild.cpp:188-192`) calls `CTableGuild::Motto` (`GameServer/GameDB.cpp:5271-5314`).
  No guild: no message. A query fault: "Motto Change failed, try later" (`GameDB.cpp:5286`). An update of not 1 row:
  "Only guild leader can change guild's motto" (`GameDB.cpp:5292`).
- Success: `CMD_MM_GUILD_MOTTO` (`GameDB.cpp:5296-5300`) goes to each game server: each online member gets
  [913](#guild-info-913) with the new motto (`GameServer/GameAppNet.cpp:1464-1500`). `CMD_MP_GUILD_MOTTO`
  (`GameDB.cpp:5302-5305`) changes the motto in the group server (`GroupServer/GroupServerAppGuld.cpp:195-206`). The
  guild notice "Guild Motto: %s" goes to each online member as 5417 (`GameDB.cpp:5307-5311`).

**Client**

- `GuildWindow`: Change motto shows when the own permission has the Motto bit. A click opens `TextPopup` with a limit of
  49 characters. `GuildWindow` refuses a character that is not an ASCII letter, an ASCII digit or a character outside
  ASCII other than the full-width space, and a motto of more than 49 bytes (2 bytes for each character outside ASCII,
  `ServerText.CountBytes`). `MessagePopup` shows the fault. A motto that passes emits `MottoChangeRequested`, and
  `WorldScene` sends `ChangeGuildMottoCommand`. The 913 of the own character changes the motto in the window.
- **The original client** (`CM_GUILD_MOTTO`, `NetPkGuild.cpp:280-286`): `CUIGuildMgr::_OnClickMottoFormOK`
  (`UIGuildMgr.cpp:518-529`) checks the word filter and `IsValidName` first.

**Gaps**

- The client has no word filter (spec #430). A character outside ASCII that has no GBK code passes the client check,
  and the server refuses the motto with no message.

## Guild permission (413)

**Type**

- C→S to the game server, opcode 413 (`CMD_CM_GUILD_PERM`). Writer: `GuildPermissionRequest`
  (`Messages/Guild/GuildPermissionRequest.cs`) through `ChangeGuildPermissionEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ChangeGuildPermissionEncoder.cs`).

**Payload**

- `u32` character id of the member, `u32` guild permission.

**Server**

- `CCharacter` at `CMD_CM_GUILD_PERM` (`GameServer/CharacterPrl.cpp:722-750`):
  - No guild, or the member is the leader: "You do not have permission to do this." (`CharacterPrl.cpp:725-729`). The
    Manage bit check in the same line is `!emGldPermMgr&guildPermission`, which is always 0, so the server does not
    check the Manage bit.
  - A character that is not in the guild of the sender: "Player not found" (`CharacterPrl.cpp:732-734`).
  - Success: the database row and, if the member is online on this game server, the permission in memory change
    (`CharacterPrl.cpp:738-741`). `CMD_MP_GUILD_PERM` (`CharacterPrl.cpp:744-748`) goes to the group server, which
    sends [5031](#guild-member-permission-5031) to each online member. No 913, no system message.
- The case has no `break` at its end (`CharacterPrl.cpp:750`), so a success continues into the handler of
  [401](#guild-create-answer-401) (`CharacterPrl.cpp:751-766`). With the 8 bytes of a correct 413 the 401 code reads
  confirm 0 and two empty strings. An empty name passes `IsValidGuildName`, so "Illegal character in Guild name!" does
  not come. Confirmed on the testing server (2026-12-03): after a 413 from `GM1` for `GM2`, both got 5031
  `0000001000000021` and no system message. `Guild::cmd_CreateGuild` (`Guild.cpp:23-34`) clears the create flag that the
  NPC set and returns, because confirm is 0. A player that has the create dialog open when the own permission change
  goes out loses the create: the next 401 gives no guild and no message.

**Client**

- `GuildWindow`, Members tab: Permissions shows only when the own permission has the Manage bit, because the server does
  not check it. It is disabled while no member is selected and on the row of the leader, and the tooltip says why. A
  click opens `GuildPermissionEditor` at the right edge of the guild window (or at the left edge when the screen has no
  room), and a click while it is open closes it. The editor shows the selected member and follows the selection. A new
  member or a new saved permission sets the 10 toggles again from the permission of the member. Confirm is disabled
  while the toggles give the saved permission. Confirm emits `PermissionChangeRequested` with the 10 toggles, and the
  bits 256, 512, 1024 and 2048 of the member as they were. `WorldScene` sends `ChangeGuildPermissionCommand`. The 5031
  answer changes the member in the list and the saved permission in the editor.
- **The original client** (`CS_SetGuildPerms`, `PacketCmd_CS.cpp:1366-1372`): the permission list of the guild form
  (`UIGuildMgr.cpp:233-242`) sends all 12 bits from its rows.

**Gaps**

- None.

## Guild leave notice (911) and guild kick notice (912)

**Type**

- S→C from the game server, opcode 911 (`CMD_MC_GUILD_LEAVE`) and opcode 912 (`CMD_MC_GUILD_KICK`). Readers:
  `GuildLeaveNotice` (`Messages/Guild/GuildLeaveNotice.cs`) through `GuildLeaveDecoder`, and `GuildKickNotice`
  (`Messages/Guild/GuildKickNotice.cs`) through `GuildKickDecoder` (`src/OpenPKO.Client.LegacyBridge/Guild/`).

**Payload**

- No fields.

**Server**

- 911: `CTableGuild::Leave` (`GameServer/GameDB.cpp:5164-5166`), the only send site, to the character after a
  successful [408](#guild-leave-408).
- 912: `CTableGuild::Kick` (`GameServer/GameDB.cpp:5095-5097`), the only send site, to the sender of a successful
  [407](#guild-kick-407), not to the kicked character.

**Client**

- Both decoders read the packet and return `null`: no event. 913, 5030 and the system messages carry the change.
- **The original client** (`NetIF.cpp:178-179`): `MC_GUILD_LEAVE` and `MC_GUILD_KICK` (`NetPkGuild.cpp:313-321`)
  read nothing and do nothing.

**Gaps**

- None.

## Guild challenge list (905)

**Type**

- S→C from the game server, opcode 905 (`CMD_MC_GUILD_LISTCHALL`). Reader: `GuildChallengeList`
  (`Messages/Guild/GuildChallengeList.cs`), with the rank `GuildChallengeEntry`, through `GuildWarRanksDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/GuildWarRanksDecoder.cs`).

**Payload**

- `u8` leader flag, 1 when the player is the leader of a guild.
- Then 3 ranks, rank 1 first. Each rank starts with `u8` rank. A 0 is an empty rank and has no more fields. A rank
  that is not 0 has `u8` closed flag, `string` holder guild name, `string` challenger guild name (empty for no
  challenger) and `i32` bid.
- Short form 1: a rank with a holder whose challenger guild the server cannot find is one byte 0, the same as an empty
  rank.
- Short form 2: a 905 with no fields.
- The testing server sent `01 00 00 00` to `GM1`, a guild leader, with no rank held.

**Server**

- `CTableGuild::ListChallenge` (`GameServer/GameDB.cpp:5666-5755`) writes the packet:
  - The leader flag is 1 when the id of the character is the `leader_id` of its guild (`GameDB.cpp:5688-5698`), and 0
    for a player with no guild (`GameDB.cpp:5706-5709`). When the guild row of the player is not found, the server
    gives the message "inquiry guild informaion failed, try later" and sends no 905 (`GameDB.cpp:5699-5704`).
  - Each rank comes from the guild with that `challlevel` (`GameDB.cpp:5711-5752`). The closed flag is `challstart`
    and the bid is `challmoney`. A challenger id with no guild row gives short form 1 (`GameDB.cpp:5735-5738`).
- Send sites of `ListChallenge`:
  - The NPC option "View Top 3 Guild" of Guildmaster Forlan in Shaitan City (`r_talk72`,
    `server/GameServer/resource/script/MisScript/NpcScript01.lua:4523-4528`) calls the Lua function `ListChallenge`
    (`GameServer/CharScript.cpp:4924-4944`). The NPC dialog code runs the option through
    `server/GameServer/resource/script/MisSdk/NpcSdk.lua:1539-1540` and `server/GameServer/Addons/npcexploit.lua:283-284`.
  - A successful [412](#guild-rank-claim-412) (`GameDB.cpp:5451`).
  - A successful [411](#guild-challenge-411) on an empty rank (`GameDB.cpp:5568`) and on a held rank
    (`GameDB.cpp:5662`).
- The Lua function `GuildBid` (`server/GameServer/Addons/packet.lua:75-79`) sends short form 2. No script calls it.

**Client**

- `GuildWarRanksDecoder` returns `GuildWarRanksReceivedEvent(IsLeader, Ranks)` with 3 `GuildWarRank` rows, rank 1 first.
  An empty rank and both short forms give `IsHeld` false. Short form 2 gives `IsLeader` false.
- `WorldScene` makes a `GuildWar` from the event and the guild name of the player, and `HudScreen.ShowGuildWar` opens
  `GuildWarWindow`, or fills it when it is open. A new 905 after a bid fills the open window.
- `GuildWarWindow` shows a row for each rank: the rank number, the holder ("No holder"), the challenger ("No
  challenger"), and the bid. An empty rank shows its first bid with the caption "First bid". A closed rank shows
  "Closed" in the place of Bid.
- Only with the leader flag, each rank that is not closed has a Bid button. `GuildWar.FindRankFaultKey` disables the
  button and its tooltip gives the reason: the guild of the player holds a rank (on an empty rank), holds this rank,
  holds a rank above it, or is the challenger of this rank. The holder and the challenger are compared with the guild
  name of the player.
- **The original client** (`MC_GUILD_LISTCHALL`, `NetPkGuild.cpp:334-354`): reads the same fields and
  `NetMC_GUILD_CHALLINFO` (`NetGuild.cpp:338-342`) shows the form. `CGuildChallengeMgr::SetContent`
  (`UIGuildChallengeForm.cpp:112-138`) keeps a bid of -1 for an empty rank, and the closed flag only when it is 1. The
  original form does not read the leader flag: each player has the bid buttons.

**Gaps**

- A rank in short form 1 shows as empty, so a bid on it sends 412, and the server refuses it with "Guild [%s] rank
  %d !".

## Guild challenge (411)

**Type**

- C→S to the game server, opcode 411 (`CMD_CM_GUILD_CHALLENGE`). Writer: `GuildChallengeRequest`
  (`Messages/Guild/GuildChallengeRequest.cs`) through `ChallengeGuildWarRankEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ChallengeGuildWarRankEncoder.cs`).

**Payload**

- `u8` rank, 1 to 3, then `i32` bid.

**Server**

- `CCharacter` at `CMD_CM_GUILD_CHALLENGE` (`GameServer/CharacterPrl.cpp:835-841`) calls `Guild::cmd_GuildChallenge`
  (`Guild.cpp:193-211`). A locked bag gives "Inventory locked,can not challenge guild" and the study state gives
  "Studying mode, can not challenge guild". Then `CTableGuild::Challenge` (`GameServer/GameDB.cpp:5456-5664`):
  - No guild, a rank outside 1 to 3, or a player that is not the leader: no message.
  - A bid of 0: "Bid for guild  must greater than 0".
  - The guild of the player is the challenger of any rank: "Challenge a guild a time, you are already [%s]
    challenger!".
  - An empty rank: the same as [412](#guild-rank-claim-412) with no check of a rank that the guild holds. A bid below
    the first bid or above the gold of the player gives "Rank %d guild need gold(%uG)!". Else the guild takes the rank,
    the gold goes, and the server sends 905 (`GameDB.cpp:5534-5570`).
  - A held rank: "Can not challenge lower level guild" when the guild of the player holds a rank above it, "Can not
    challenge your own guild" when it holds this rank, "Not enough gold (%u)" for a raise below 50,000, "Bid failed.
    Not enough Gold! (%u) gold" with too little gold. A closed rank changes no row and gives "Guild challenge failed,
    try later !" (`GameDB.cpp:5625-5645`).
  - Success: the gold goes, the gold of the last challenger goes back to it through `CMD_MP_GUILD_CHALLMONEY`, and the
    server sends 905 (`GameDB.cpp:5647-5662`).

**Client**

- `GuildWarWindow`: Bid on a held rank opens `QuantityPopup` "Bid for rank I" with the current bid plus 50,000. A bid
  below that amount, or of 2,000,000,000 or more, opens `MessagePopup` over the input. The amount then goes to
  `ConfirmPopup` "Bid 6,250,000 gold for rank I against Black Sails?". Bid emits `BidRequested`, and `WorldScene`
  sends the command of `GuildWar.CreateBid`, `ChallengeGuildWarRankCommand`, only when the checks pass.
- **The original client** (`CM_GUILD_CHALL`, `NetPkGuild.cpp:288-296`): `CGuildChallengeMgr::ChargeMoney`
  (`UIGuildChallengeForm.cpp:214-273`) does the rank checks, `IsValid` (`UIGuildChallengeForm.cpp:287-313`) the amount
  checks, and `SendChallegeProtocol` (`UIGuildChallengeForm.cpp:94-105`) sends 411 for a held rank.

**Gaps**

- The client checks the challenger only for the selected rank. The server refuses a bid on each rank while the guild
  is the challenger of a different rank, with its own message.
- The server compares the character id of the player with the challenger guild id for "You are already challenger for
  guild war" (`GameDB.cpp:5600`). The client does the check with guild names.

## Guild rank claim (412)

**Type**

- C→S to the game server, opcode 412 (`CMD_CM_GUILD_LEIZHU`). Writer: `GuildRankClaimRequest`
  (`Messages/Guild/GuildRankClaimRequest.cs`) through `ClaimGuildWarRankEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/ClaimGuildWarRankEncoder.cs`).

**Payload**

- `u8` rank, 1 to 3, then `i32` bid.

**Server**

- `CCharacter` at `CMD_CM_GUILD_LEIZHU` (`GameServer/CharacterPrl.cpp:842-848`) calls `Guild::cmd_GuildLeizhu`
  (`Guild.cpp:212-215`), which calls `CTableGuild::Leizhu` (`GameServer/GameDB.cpp:5326-5454`):
  - No guild, a rank outside 1 to 3, or a player that is not the leader: no message.
  - A bid of 0: "Bid for guild leader must greater than 0".
  - The guild of the player is the challenger of any rank: "Challenge a guild a time, you are already [%s]
    challenger!".
  - The rank has a holder: "Guild [%s] rank %d !". The guild of the player holds a rank: "Ranking guild %d!".
  - A bid below the first bid (5,000,000, 3,000,000, 1,000,000) or above the gold of the player: "rank %d guild, need
    gold (%uG)!".
  - Success: the guild takes the rank, the gold goes, the server gives "Congradulation, your guild [%s] rank %d !" and
    sends 905 (`GameDB.cpp:5446-5451`).

**Client**

- `GuildWarWindow`: Bid on an empty rank opens `QuantityPopup` with the first bid of that rank, then `ConfirmPopup`
  "Bid 1,000,000 gold for rank III?". `WorldScene` sends `ClaimGuildWarRankCommand` from `GuildWar.CreateBid`.
- **The original client** (`CM_GUILD_LEIZHU`, `NetPkGuild.cpp:297-305`): `SendChallegeProtocol`
  (`UIGuildChallengeForm.cpp:94-105`) sends 412 for a rank with a bid of -1, an empty rank.

**Gaps**

- None.

## Guild bank action (6414)

**Type**

- C→S to the group server, opcode 6414 (`CMD_CP_GUILDBANK`). Writer of the item form: `GuildBankMoveRequest`
  (`Messages/Guild/GuildBankMoveRequest.cs`) through `MoveVaultItemEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/MoveVaultItemEncoder.cs`). Writer of the gold form: `GuildBankGoldRequest`
  (`Messages/Guild/GuildBankGoldRequest.cs`) through `VaultGoldEncoder`
  (`src/OpenPKO.Client.LegacyBridge/Guild/VaultGoldEncoder.cs`).

**Payload**

- `u8` form. 0 is an item move, 1 is a gold action.
- Item form: the fields of a [bank move](actions.md#bank-26): `u8` source, `i16` source slot, `i16` count, `u8` target,
  `i16` target slot. A side is 0 for the bag and 1 for the vault. The target slot -1 leaves the slot to the server. A
  move inside the vault has 1 for both sides and the count 0.
- Gold form: `u8` action, 0 to withdraw or 1 to deposit, then `i32` gold.
- There is no world id.

**Server**

- `GroupServerAppServ.cpp:297-348` sends the packet on to the game server as `CMD_PM_GUILDBANK`:
  - A guild id below 1 or above 200: the packet is dropped with no message.
  - 10 packets of the guild wait: the error text 5414 "Guild Bank is currently busy. Try again later."
  - The packet goes to the game server at once and also into the queue of the guild. When the game server finishes an
    action, the group server removes the first entry of the queue and sends the next entry again
    (`GroupServerAppServ.cpp:350-370`). So with two members at the same moment, one action gets to the game server two
    times. The 3 seconds refuse the copy: nothing moves twice, but the member can see a second "Please calm down" text.
- `CMD_PM_GUILDBANK` (`GameServer/CharacterPrl.cpp:48-197`) checks in this order:
  - Less than 3 seconds after the last accepted action of the player, item or gold: the notice 860 "Please calm down
    Don't spam! %ds left!".
  - A dead player: "Dead pirates are unable to trade."
  - The player controls a ship: "Must be on land to use the guild bank."
  - Not in a safe zone: "Must be in safe zone to use the guild bank."
  - Then the 3 seconds start, also for a move that fails after this point.
- `CCharacter::Cmd_GuildBankOper` (`GameServer/CharacterCmd.cpp:1732-1880`) does the item move. Each failure comes as
  [ITEM_FAILED](actions.md#item_failed-15):
  - KBLOCK: no guild, a source in the vault with no Take permission, a target in the vault with no Deposit permission, a
    locked bag, the security lock with the bag as the source, or a character that reads a book. So a move inside the vault
    needs both permissions, and the server permits a withdrawal while the bag has the security lock.
  - TYPE for a deposit: a locked item (`dwDBID` is not 0), an item that the script `OnBankItem`
    (`addons/gameserver.lua:9`) refuses, or an item that cannot be traded, by its table entry or its instance.
  - The rest is as in a [bank move](actions.md#bank-26): the same stacks, the same order of the slots, and no message when
    a part or nothing fits.
- After a success the mover gets a [GUILDBANK](actions.md#guildbank-30) sync of the type BANK for each changed side of the
  vault and a KITBAG sync of the type BANK for the bag. Then each online member gets a GUILDBANK sync with INIT.
- The log gets an entry for each move between the bag and the vault, with the count of the packet, also when a part or
  nothing fits (`CharacterPrl.cpp:80-105`).
- The gold form (`CharacterPrl.cpp:110-190`) needs the Take permission for the action 0 and the Deposit permission for
  the action 1. A bag lock does not stop it.
  - The server lowers a withdrawal to 2,000,000,000 minus the gold of the player, then to the vault gold. It adds the
    asked gold to the gold of the player as an `i32` first, so a sum above 2,147,483,647 passes the first check.
  - It lowers a deposit to the gold of the player, then to 9,223,372,036,854,775,807 minus the vault gold.
  - No permission, an unknown action or less than 1 gold after that: nothing happens and there is no message. The
    3 seconds run.
  - Success: the log gets an entry, the player gets the new gold in an
    [attribute sync](attributes.md) with the reason TRADE, and the members get [893](#guild-bank-gold-893).

**Client**

- `StorageGrid` in `VaultView` (`src/OpenPKO.Client/Features/Guild/VaultView.cs`) and `InventoryWindow` start the moves with
  the inputs of the bank. `Vault` checks the permission of the own row in the guild member list, the wait of 3 seconds,
  the locked bag, the locked item, the item that cannot be traded and the room, and gives a `MoveVaultItemCommand`.
  `WorldScene.SendVaultMove` sends it, or writes the system message. The vault shows the wait on its own slots, but the
  bag does not, so a Shift + left click in the bag during the wait writes "The vault is busy. Try again in 3 s."
- The wait starts when `Vault` gives the command. A move that the client refuses starts no wait. No move waits in a queue.
- Shift + left click and "Deposit" in the item menu of the bag act on the vault only when the Vault tab is open and no
  other window that takes bag items is open (`HudScreen.FindVaultTarget`). An open item menu keeps its target: when the
  target goes away, so does the entry. The count question of "Deposit" closes when one of the other windows opens. The
  count question of a drag onto a vault slot stays.
- `VaultGoldActions` (`src/OpenPKO.Client/Features/Guild/VaultGoldActions.cs`) has "Deposit gold" and "Withdraw gold" on the
  Vault tab. Each button shows only with its permission and asks for the gold with `QuantityPopup`. `Vault` gives the
  limit: the gold of the player for a deposit, the smaller of the vault gold and 2,000,000,000 minus the gold of the
  player for a withdrawal. A limit of 0 and the wait disable the button, and its tooltip gives the reason. An open question
  follows its limit, and closes at the limit 0, at a lost permission and at the start of the wait.
- `WorldScene` gives the gold to `Vault.DepositGold` or `Vault.WithdrawGold`, which checks the permission, the wait and the
  limit again and gives a `DepositVaultGoldCommand` or a `WithdrawVaultGoldCommand`. The gold actions and the item moves
  share one wait. A locked bag does not stop a gold action.
- **The original client** (`CS_GuildBankOper`, `PacketCmd_CS.cpp:128-143`) sends nothing at sea and shows "Not available
  at sea". It has no wait and no permission check for a move, and refuses 15 item ids
  (`UIGuildBankForm.cpp:158-162`). Our client has no such list, because the script of the server decides. For gold
  (`PacketCmd_CS.cpp:145-169`) its limit of a withdrawal does not include the vault gold (`UIGuildBankForm.cpp:77-79`).

**Gaps**

- The text 5414 of a full queue is not read, so that refusal shows nothing.
- A guild with an id above 200 gets no answer to a move. The client cannot see this.
- Two members at the same moment can cause a second "Please calm down" text with no fault of the member.
- No move and no gold action was run live. The wait of the client has no margin over the 3 seconds of the server.

## Guild bank gold (893)

**Type**

- S→C from the game server, opcode 893 (`CMD_MC_UPDATEGUILDBANKGOLD`). Reader: `GuildBankGoldNotice`
  (`Messages/Guild/GuildBankGoldNotice.cs`).

**Payload**

- `string` gold: decimal digits, 0 to 9,223,372,036,854,775,807. There is no world id and no guild id.

**Server**

Both situations go through `CPlayer::GetGuildGold` (`Player.cpp:939-955`), which sends the gold of the guild of the player,
and only with the "View vault" permission:

- After a [vault request](actions.md#requestguildbank-31) (`CharacterPrl.cpp:2366`), also when the request itself fails.
- After each gold action of a member (`CMD_MM_UPDATEGUILDBANKGOLD`, `GameAppNet.cpp:1434-1465`). The loop has no guild
  check, so each online player with the permission gets the gold of their own guild again. An item move sends no 893.

The permission is the one of the controlled character. The server sets it only for the main character, so a player that
controls a ship can get no 893.

**Client**

- `VaultGoldDecoder` (`src/OpenPKO.Client.LegacyBridge/Guild/VaultGoldDecoder.cs`) gives `VaultGoldChangedEvent`. The
  subscriber is `WorldScene.ChangeVaultGold`, which keeps the gold in `Vault`, also with the guild window closed and during
  a map change. The gold goes away together with the vault contents.
- `GuildWindow` shows the gold in the guild details on each tab, with the "View vault" permission of the own row. Before the
  first 893 the line shows "—", and "Withdraw gold" is disabled with no reason.
- A string that is not a number in this range gives an `InvalidDataException`. `GateConnection` logs it, the packet is
  dropped and the connection stays.
- **The original client** (`SC_UpdateGuildGold`, `PacketCmd_SC.cpp:77-80`) shows the string with thousands separators
  (`UIGuildBankForm.cpp:54-57`).

**Gaps**

- The bytes of the `GuildBankGoldNotice` tests are built after the server writer (`WRITE_STRING` of `to_string`). They are
  not captured.
- A gold below 0 in the database comes as a number above the range and is dropped.
- The missing 893 on a ship is from the source. It was not run live.
