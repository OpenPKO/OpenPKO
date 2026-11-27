# Guild packets

`Messages/` is short for `src/Top.Legacy.Protocol/Messages/`.

## Guild info (913)

**Type**

- S→C from the game server, opcode 913 (`CMD_MC_GUILD_INFO`). Reader: `GuildInfo` (`Messages/Guild/GuildInfo.cs`)
  through `GuildInfoDecoder` (`src/Top.Client.LegacyBridge/Guild/GuildInfoDecoder.cs`).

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
  nameplate shows the new guild name. For the own character it also changes the own launched ship, the HUD player
  state and the Guild tab of the chat panel (`ChatLog.ChangeGuild`, a tab while the guild id is not 0, see
  [chat.md](chat.md#guild-world-and-trade-messages-5405-5402-5401)).
- **The original client** (`NetMC_GUILD_INFO`, `NetGuild.cpp:279-334`): for the own character it changes the guild of
  the character and of each own ship, and the motto in the guild window. For another character it finds the character
  in the scene by character id and changes its guild.

**Gaps**

- The client has no guild window, so the motto and the permission change only the character state.
- The ship of another player in view keeps its old guild name until it appears again. The packet names the character,
  not the ship.
- An event that arrives while the player is not standing in the world (during a map load) is dropped. The next map
  entry gives the guild id again.
