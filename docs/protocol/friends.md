# Friend window packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the GM list (5032). The original client shows it as the GM group of the friend window.
- The reader and writer are pinned on bytes built by hand from the confirmed C++ source. No capture yet.
- The server says when a GM logs in or out. Our client keeps the list and writes the system chat lines. Nothing
  shows the list yet.

---

## GM info (5032)

**Type**

- S→C group, opcode 5032 (`CMD_PC_GM_INFO`). Reader: `GmInfo` (`Messages/Friends/GmInfo.cs`), with `GmInfoEntry`
  and `GmInfoMember` in the same folder, through `GmInfoDecoder`.

**Payload**

- `u8` kind, then by kind (`NetCommand.h:788-792`, read by `PC_GM_INFO`, `NetPkChat.cpp:391-431`):
  - 1 `MSG_FRND_REFRESH_START`: `u8` count, then count times: `u32` character id, `string` name, `string` motto,
    `u16` icon, `u8` status (not 0 is online).
  - 2 `MSG_FRND_REFRESH_ADD`: `string` group (always `"GM"`), `u32` character id, `string` name, `string` motto,
    `u16` icon.
  - 3 `MSG_FRND_REFRESH_DEL`, 4 `MSG_FRND_REFRESH_ONLINE`, 5 `MSG_FRND_REFRESH_OFFLINE`: `u32` character id.

**Server**

- `GroupServer/src/GroupServerAppFrnd.cpp:305`, kind start: `PC_GM_INIT`, sent to the player who begins play
  (`MP_ONLINE`, `GroupServerAppServ.cpp:1540`). The list comes from `friend_tbl::get_gm_dat`
  (`Libraries/Util/src/db.cpp:2012`): characters of accounts with a GM level above 0 that have a memory address,
  so only GMs that are online. The status byte is 1 when the address resolves to a player.
- `GroupServer/src/GroupServerAppFrnd.cpp:327`, kind add: `PC_GM_INIT` again, when the player who begins play has a
  GM level above 0. It goes to every player in the world except the GM (`:347-351`).
- `GroupServer/src/Player.cpp:233`, kind delete: `Player::EndPlay`, when a GM ends play. It goes to all clients.
- No server writes kinds 4 and 5. The online write in `PC_GM_INIT` is commented out (`:328-331`).

**Client**

- `GmInfoDecoder` returns:
  - start: `GmListReceivedEvent` with one `GmListMember(CharacterId, Name, IsOnline)` for each entry;
  - add: `GmLoggedInEvent` with an online `GmListMember`;
  - delete: `GmLoggedOutEvent(CharacterId)`;
  - online and offline: `GmOnlineStateChangedEvent(CharacterId, IsOnline)`.
- `WorldScene` passes each event to `GmList` (`Features/Friends/GmList.cs`):
  - start: `Replace` replaces the list. No chat line, the same as `NetGMStart` (`NetChat.cpp:323`).
  - add: if the GM is not in the list, `TryAdd` adds it and the system chat gets `GM [name] is now Online!`
    (`NetGMAdd`, `NetChat.cpp:333-340`).
  - delete: if the GM is in the list, `Remove` removes it and the system chat gets `GM [name] is now Offline.`
    (`NetGMDel`, `NetChat.cpp:366-372`).
  - online and offline: if the GM is in the list, `ChangeOnlineState` sets the state and the system chat gets the
    online or the offline line (`NetGMOnline`, `NetGMOffline`, `NetChat.cpp:342-364`).

**Gaps**

- The motto, the icon and the add group are read and dropped. Nothing shows the GM list.
- An add for a GM that is in the list but offline writes nothing and leaves the GM offline, the same as the original.
  This build never sends such a list entry, because the start list holds only online GMs.
- An unknown kind throws `InvalidDataException` and is logged at Error. The original client ignores it.
