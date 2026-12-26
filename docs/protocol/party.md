# Party packets

See [README.md](README.md) for the file path conventions.

## Summary

- This file covers the party invite flow (5001, 5003, 6002, 6003), the invite request, leave and kick (6001, 6004,
  6005), the member list (5002), the member vitals (519), the leader id (524), the fight ask (21), the fight invite
  (543) and the fight answer (22).
- The invite readers and writers are pinned on bytes built by hand from the confirmed C++ source. The 5002, 519 and 524
  readers are pinned on bytes captured from the local server on 2026-09-27: `T1` (account one) and `Observer2` (account
  two) joined, left, were kicked and the leader left.
- The server can end an invite for five reasons. Our client reads and maps all five, but only busy and timeout are
  caused by a direct player action; the other three are side effects of other state changes (see Gaps).

---

## Party invite (5001) / invite cancel (5003) / accept (6002) / refuse (6003)

**Types**

- Reader: `PartyInvite` (`Messages/Party/PartyInvite.cs`) through `PartyInviteDecoder`.
- Reader: `PartyInviteCancel` (`Messages/Party/PartyInviteCancel.cs`) through `PartyInviteCancelDecoder`.
- Writer: `PartyAccept` (`Messages/Party/PartyAccept.cs`) through `AcceptInviteEncoder`.
- Writer: `PartyRefuse` (`Messages/Party/PartyRefuse.cs`) through `DeclineInviteEncoder`.

**Payload**

- PartyInvite (5001): `string` inviter name, `u32` inviter character id, `u16` head icon. Confirmed against both the
  server write (`GroupServerAppTeam.cpp:78-81`, `WriteString` then `WriteLong` then `WriteShort`) and the original
  client's read (`NetPkChat.cpp:341-347`). The icon is read and then dropped — the design does not show it.
- PartyInviteCancel (5003): `u8` reason, `u32` inviter character id. Confirmed against every server write site (all
  `WriteChar(reason)` then `WriteLong(chaid)`) and the original client's read (`NetPkChat.cpp:349-354`). Reason codes,
  `sources/Libraries/common/include/NetCommand.h:777-781`:

  | Code | Name | Meaning |
  |---|---|---|
  | 1 | `MSG_TEAM_CANCLE_BUSY` | a newer invite evicted this one |
  | 2 | `MSG_TEAM_CANCLE_TIMEOUT` | the invite timed out |
  | 3 | `MSG_TEAM_CANCLE_OFFLINE` | the inviter is no longer reachable |
  | 4 | `MSG_TEAM_CANCLE_ISFULL` | the inviter's team is now full |
  | 5 | `MSG_TEAM_CANCLE_CANCEL` | the invite is stale (see Server, below) |

- PartyAccept (6002) / PartyRefuse (6003): `u32` inviter character id, nothing else. Confirmed against the client
  send (`NetPkChat.cpp:102-118`, `CS_Team_Confirm`/`CS_Team_Refuse`, a single `WriteLong`) and the server handlers
  (`GroupServerAppTeam.cpp:274-276` and `:86-88`, a single `ReadLong`).

**Server**

- CMD_PC_TEAM_INVITE (5001) has exactly one send site in the whole server tree: `GroupServerAppTeam.cpp:78-81`, inside
  `CP_TEAM_INVITE`.
- CMD_PC_TEAM_CANCEL (5003) has six send sites, all in `GroupServerAppTeam.cpp`, all to the invited player:
  - `:72-75`, reason busy: `Invitation::BeginInvited` (`Invitation.cpp:17-39`) evicts the oldest pending invite when
    the invitee already holds `InvitedMax` pending invites (`Invitation.cpp:24-28`) — a per-invitee cap, not a global
    one. The handler sends this and then the new invite's own 5001 back to back (`:77-82`), so a client can see a
    busy cancel immediately followed by a fresh invite in one round trip.
  - `:578-581`, reason offline: the periodic sweep `Player::TeamInvitedCheck` (driven by `Invitation::_Run`,
    `Invitation.cpp:84-92`) finds the inviter's stored character id no longer matches the inviter's current one (the
    inviter switched character).
  - `:586-589`, reason party full: the inviter's team has reached `MemberMax` by the time the sweep runs (`:583`).
  - `:594-598`, reason cancelled: the inviter still has a team, but is no longer its leader (`:591`).
  - `:607-611`, reason cancelled: the invitee already has a team of more than one member by the time the sweep runs
    (`:599`) — this invite is stale.
  - `:620-624`, reason timeout: `GetCurrentTick() - invited->m_tick >= const_team.PendTimeOut` (`:612`).
  - No explicit "inviter withdraws the invite" opcode or code path was found. Both cancelled cases are always a side
    effect of other state changes, never a direct player action, in this build.
- CMD_CP_TEAM_ACCEPT (6002) is handled at `GroupServerAppServ.cpp:481`, which forwards to `GroupServerAppTeam.cpp:274-276`.
- CMD_CP_TEAM_REFUSE (6003) is handled at `GroupServerAppServ.cpp:484`, which forwards to `GroupServerAppTeam.cpp:86-88`.
- Server settings, group server `[team]` config, read in `GroupServerAppInit.cpp:80-82`:
  - `InvitedTime` → `const_team.PendTimeOut` (milliseconds), enforced at `GroupServerAppTeam.cpp:612`.
  - `MaxInvitedNum` → `const_team.InvitedMax`, enforced at `Invitation.cpp:24`.
  - `MaxPersonNum` → `const_team.MemberMax`, used at `GroupServerAppTeam.cpp:22` and `:583`.
  - This build has no compiled-in fallback for these; the reference config's values are 30 s / 5 / 5.

**Client**

- **Receive an invite:** `PartyInviteDecoder` returns `PartyInvitedEvent(InviterId, InviterName)`. `WorldScene`
  calls `PartyInviteQueue.AddInvite`, timestamped with `DateTime.UtcNow` at the moment the event is handled, and shows
  the queue on the HUD.
- **Receive an invite end:** `PartyInviteCancelDecoder` returns
  `PartyInviteEndedEvent(InviterId, (PartyInviteEndReason)Reason)`. `WorldScene` calls
  `PartyInviteQueue.RemoveInvite`. The reason travels on the event but nothing shows it yet (`// TODO`: the System
  line, once chat exists).
- **Send an answer:** the invite card's Accept or Decline button raises a signal with the inviter id, relayed through
  `HudScreen` to `WorldScene.AcceptInvite` / `DeclineInvite`. Both send the command and call
  `PartyInviteQueue.RemoveInvite` at once, before any server reply arrives.
- **The original client** (`TeamInviteFormMgr.cpp`): one window per inviter, keyed by inviter id.
  `AddInviteForm` (`:28-72`) refuses to open a second window for an id already open (`:30`) — mostly redundant, since
  the server itself already refuses a second pending invite from the same inviter and sends no second 5001
  (`GroupServerAppTeam.cpp:49-56`). No countdown timer exists anywhere in the form. Both buttons remove the window at
  once, before any server reply (`_MainMousePlayerGroupEvent`, `:103-115`) — our client matches this. No Esc binding
  was found on the form.

**Gaps**

- The bridge test builds bytes for all five cancel reasons by hand from the confirmed field layout above. Only busy
  and timeout are reachable from a direct player action in this build; a live capture of offline, party-full and
  cancelled would need contrived server states (see Server, above) and was not attempted.
- The client hardcodes the 30 s invite duration for its own countdown display (`PartyInviteQueue.InviteSeconds`,
  `// TODO`: a server-declared value). The server's own timeout (`InvitedTime`) is authoritative; a mismatch only
  changes how early or late the display reaches zero relative to the real end event, never whether the invite ends.

---

## Party invite request (6001) / leave (6004) / kick (6005)

**Types**

- Writer: `PartyInviteRequest` (`Messages/Party/PartyInviteRequest.cs`) through `InviteToPartyEncoder`.
- Writer: `PartyLeave` (`Messages/Party/PartyLeave.cs`) through `LeavePartyEncoder`.
- Writer: `PartyKick` (`Messages/Party/PartyKick.cs`) through `KickPartyMemberEncoder`.

**Payload**

- PartyInviteRequest (6001): `string` name of the invited character, nothing else. Confirmed against the client send
  (`NetPkChat.cpp:92-100`, `CS_Team_Invite`, a single `WriteString`) and the server handler
  (`GroupServerAppTeam.cpp:30`, a single `ReadString`).
- PartyLeave (6004): no body. Confirmed against the client send (`NetPkChat.cpp:130-137`, `CS_Team_Leave`) and the
  server handler (`GroupServerAppTeam.cpp:367-370`, which reads nothing).
- PartyKick (6005): `u32` member id, nothing else. Confirmed against the client send (`NetPkChat.cpp:120-128`,
  `CS_Team_Kick`, a single `WriteLong`) and the server handler (`GroupServerAppTeam.cpp:466`, a single `ReadLong`).
  The member id is the character id of the 5002 list, which equals the world id of the member's main character (see
  Party refresh). It is not the character type id of the view packets.

**Server** (all in `GroupServer/src/GroupServerAppTeam.cpp`)

- CMD_CP_TEAM_INVITE (6001) is handled at `GroupServerAppServ.cpp:478`, which forwards to `CP_TEAM_INVITE` (`:8`).
  The server checks in this order. Each refusal goes to the inviter as a system message (`Player::SendSysInfo`,
  `GroupServer/src/Player.cpp:275-282`, opcode 517 `CMD_MC_SYSINFO`):
  - `:18-21`: the inviter is in a party and does not lead it.
  - `:22-25`: the inviter's party already has `MemberMax` members.
  - `:31-34`: the name is longer than 16 bytes. No message: the packet is ignored. An empty name goes on to the next
    check.
  - `:36-42`: no player in the world has that character name, or it is the inviter.
  - `:43-48`: the invited player is already in a party.
  - `:49-55`: the inviter already has an open invite to that player.
  - `:56-61`: the invited player does not take requests (`Player::CanReceiveRequests`).
  - Else `:62-83`: the server opens the invite and sends 5001 to the invited player. When that player already holds
    `InvitedMax` invites, the oldest ends first with a busy 5003 (see Party invite).
- CMD_CP_TEAM_LEAVE (6004) is handled at `GroupServerAppServ.cpp:487`, which forwards to `CP_TEAM_LEAVE` (`:367`).
  - `:370`: a player in no party is ignored.
  - Else `:378`: a 5002 of kind leave goes to all members, the leaver included, and `CMD_PM_TEAM` goes to the game
    server, which sends the 524 leader notices. With two members the leader leaves too and the party ends
    (`:445-448`).
  - The group server also calls this handler itself when a player switches character or logs out
    (`GroupServer/src/Player.cpp:94`).
- CMD_CP_TEAM_KICK (6005) is handled at `GroupServerAppServ.cpp:490`, which forwards to `CP_TEAM_KICK` (`:460`).
  - `:463`, `:465`: a player in no party, or a player who does not lead the party, is ignored. No message.
  - `:467-470`: an id equal to the leader's own id is ignored.
  - `:471-480`: an id that is not a member of the party is only logged on the server.
  - Else `:487`: a 5002 of kind kick goes to all members, the kicked member included, and `CMD_PM_TEAM` goes to the
    game server, as for a leave. The same end rule applies.

**Client**

- **Invite, leave, kick:** `InviteToPartyCommand(CharacterName)`, `LeavePartyCommand` and
  `KickPartyMemberCommand(MemberId)`. `OpenPKO.Client.Cli` sends them with the `invite <name>`, `leave` and
  `kick <name>` steps. `kick` takes the member id from the last `PartyChangedEvent` member list.
- **Player menu:** the Party invite entry of `PlayerMenu` sends `InviteToPartyCommand` with the target name
  (`WorldScene.InviteToParty`). Below level 8 it shows `party.invite.low-level` (string 866) and sends nothing. The
  Leave party entry sends `LeavePartyCommand`. It shows when the main character has a party and the target has the
  same team leader id, the main character included. The Kick entry sends `KickPartyMemberCommand` with the member id.
  The entries have the order of the original menu (`Client/scripts/lua/forms/player.clu:303-317`). Kick comes after PM,
  as in the party menu of the original (`Client/scripts/lua/forms/chat.clu:152-153`).
  The menu shows only the entries that the player can use now. With no entry, it does not open. While
  `MapEnteredEvent.CanParty` is off, it has no party, duel or party fight entries. It opens from these places:
  - a short right click on a player in the world, on land or on a ship, the main character included;
  - a right click on the own portrait (`PlayerFrame`): only Leave party, only in a party;
  - a right click on the portrait of a party member (`PartyFrame`): PM, Kick for the party leader, Block and Follow;
  - a right click on a player name in the chat or on a guild member (`PlayerMenu.OpenName`), with no Follow entry.
- **Follow:** Alt + left click on a `PartyFrame`, and the Follow entry of the member menu, follow the member when it is
  in view. A member on land is the character whose world id is the member id. A member at sea is not in view under
  that id: it is the ship whose owner id (`CharacterState.OwnerId`) is the member id. The follow has no packet of its
  own.
- **The original client** sends 6001 from the player menu of a character in view (`UIStartForm.cpp:1365-1377`) and
  from the chat member menu (`UIChat.cpp:1148`, `:1203`, `:1256`). It sends 6004 from the player menu
  (`UIStartForm.cpp:1381-1385`), from the chat member menu (`UIChat.cpp:1112`) and from the menu of the player's own
  frame (`CStartMgr::_OnSelfMenu`, `UIStartForm.cpp:1911-1937`), which is disabled on the arena maps `starena1` to
  `starena3`. It sends 6005 from the chat member menu (`UIChat.cpp:1120`), with the
  id of the selected member. All three senders return with no packet when `CStartMgr::IsCanTeamAndInfo`
  (`UIStartForm.cpp:1950-1954`) is false; that flag is the `CanTeam` field of the map entry packet
  (`NetProtocol.cpp:1229`).

**Gaps**

- A refused invite looks the same as an invite that is open: the 517 system message is the only answer, and the party
  state does not change.
- The `invite` step of `OpenPKO.Client.Cli` does not check the `CanTeam` map flag or the level 8 rule. No sender checks
  the 16-byte name limit. The server does not check the map flag or the level either.
- A leave or a kick that the server ignores sends nothing back. `OpenPKO.Client.Cli` checks the party itself before it
  sends: it refuses a `leave` or a `kick` with no party, and a `kick` when another member leads the party.

---

## Party refresh (5002)

**Type**

- S→C group, opcode 5002 (`CMD_PC_TEAM_REFRESH`). Reader: `PartyRefresh` (`Messages/Party/PartyRefresh.cs`), with
  one `PartyMemberInfo` (`Messages/Party/PartyMemberInfo.cs`) for each member, through `PartyRefreshDecoder`.

**Payload**

- `u8` kind, `u8` count, then count times: `u32` character id, `string` name, `string` motto, `u16` icon. Confirmed
  against every server write (below) and the original client's read (`NetPkChat.cpp:356-375`).
- Kinds (`NetCommand.h:565-572`): 1 `TEAM_MSG_ADD` (join), 2 `TEAM_MSG_LEAVE` (leave), 6 `TEAM_MSG_KICK` (kick). Kinds
  3, 4 and 5 are game-server messages; no 5002 send site writes them.
- The list is in join order, so the leader is first. On a leave or a kick the list holds the remaining members, then
  the member that left, and the count is the count before the removal. The captured bytes show both orders: a member
  leaving (`[T1, Observer2]`) and the leader leaving (`[Observer2, T1]`).
- The character id equals the world id of the character's main character (captured: `T1` has world id 12 and list id
  12).

**Server** (all in `GroupServer/src/GroupServerAppTeam.cpp`, each sent to every member in the list)

- `:193`, kind join: `MP_TEAM_CREATE`, a party formed at a game server's request (`CMD_MP_TEAM_CREATE`, sent by the
  volunteer list answer, `CharacterPrl.cpp:1399`).
- `:293`, kind join: `CP_TEAM_ACCEPT`, a player accepts an invite (6002).
- `:378`, kind leave: `CP_TEAM_LEAVE`, a player leaves (6004). The group server also calls it when a player switches
  character or logs out (`GroupServer/src/Player.cpp:94`). With a count of 2 the leader leaves too, and the party ends
  (`:445-448`).
- `:487`, kind kick: `CP_TEAM_KICK`, the leader kicks a member (6005). The same end rule applies.
- After a map change the group server sends no 5002 (`MP_SWITCH`, `:627`, sends only `CMD_PM_TEAM` update to the game
  servers).

**Client**

- `PartyRefreshDecoder` returns `PartyChangedEvent(Kind, ChangedMemberName, Members)`:
  - join: `Joined`, the last entry's name (the member that joined), the full list;
  - leave: `Left`, the last entry's name, the list without its last entry;
  - kick: `Kicked`, the last entry's name, the list without its last entry;
  - fewer than two members after the change: an empty list (the party ended).
  - `// TODO` in the decoder: the chat message for the join, the leave and the kick.
- `WorldScene.ChangeParty` passes it to `PartyManager.ChangeMembers`: a list without the player is no party; otherwise
  the members are the list without the player, in list order, the first entry leads, and a member that stays keeps its
  vitals. `HudScreen.ShowParty` then shows one `PartyFrame` for each member and the gold ring on the player frame when
  the player leads.

**Gaps**

- The motto and the icon are read and dropped.
- A refresh with another kind (3, 4, 5) or with no members gives no event and is logged at Info.
- A leave or a kick with three or more members is covered by a test built from the captured layout, not by a capture:
  the local stack has two accounts.

---

## Party member vitals (519)

**Type**

- S→C game, opcode 519 (`CMD_MC_TEAM`). Reader: `PartyMemberVitals` (`Messages/Party/PartyMemberVitals.cs`) through
  `PartyMemberVitalsDecoder`.

**Payload**

- `u32` member id, `i32` HP, `i32` max HP, `i32` SP, `i32` max SP, `i32` level, then the look block (`LookInfo`, the
  same block as in the view packets; see [view.md](view.md)). Confirmed against the server write
  (`Player.cpp:419-428`, `WriteLookData(wpk, LOOK_TEAM)`) and the original client's read (`PacketCmd_SC.cpp:1273-1299`).
- `LOOK_TEAM` writes the full look with the item extra data (`CharacterPacket.cpp:418-484`); only the blind-chaos
  branch (`:343`) drops it, and that branch is for `LOOK_OTHER` only.
- The member id is `pMainCha->GetID()`, the main character's world id, which is the character id of the 5002 list.

**Server**

- One send site: `CPlayer::NoticeTeamMemberData` (`Player.cpp:408-431`), called by `CCharacter::OnTeamNotice`
  (`CharacterRun.cpp:285-292`) on the character's 1 s team timer (`Character.cpp:136`, `CharacterRun.cpp:147`). It goes
  to every other member (`SENDTOCLIENT2`), on any map and any game server.
- HP and SP come from the controlled character (`GetCtrlCha`), so a sailing member sends the ship's HP and SP. The level
  and the look come from the main character.

**Client**

- `PartyMemberVitalsDecoder` returns `PartyMemberVitalsChangedEvent(MemberId, PartyMemberVitals(Level, Hp,
  MaxHp, Sp, MaxSp, TypeId, Look))`. The look goes through `CharacterStateMapper.ToCharacterLook`, so it
  carries the fairy record too.
- `WorldScene.ChangePartyMemberVitals` passes it to `PartyManager.ChangeVitals`, which stores it on the member with that
  id and ignores an unknown id. The HUD row shows the level, the HP numbers, the HP bar and the SP bar, and the dead
  style at 0 HP.

**Gaps**

- The look is stored but not shown yet (ticket 09, party portraits).
- A ship look maps to no character look (null). The main character is never a ship, so the server does not send one.
- The row of a sailing member shows the HP and SP of the ship as HP and SP. The packet has no ship look and no sign
  that the member is at sea, so the row cannot show the ship render of the design.
- A dead member was not captured; the dead style is checked with made-up vitals in a probe.

---

## Party leader notice (524)

**Type**

- S→C game, opcode 524 (`CMD_MC_TLEADER_ID`). Reader: `PartyLeaderNotice` (`Messages/Party/PartyLeaderNotice.cs`)
  through `PartyLeaderNoticeDecoder`.

**Payload**

- `u32` world id, `u32` leader id. Confirmed against the server write (`Player.cpp:440-443`) and the original client's
  read (`PacketCmd_SC.cpp:1304-1316`). A leader id of 0 means no party.

**Server**

- One send site: `CPlayer::NoticeTeamLeaderID` (`Player.cpp:433-451`). It goes to every other member
  (`SENDTOCLIENT2`) and to every player in view of the character (`NotiChgToEyeshot`), owner included. A client in the
  party that also sees the character gets it twice (captured).
- Callers:
  - `CGameApp::ProcessTeamMsg` (`GameAppNet.cpp:1166`), for each game-server team message: join, leave and the update
    after a map change. The leader id is the first member's database character id (`:1165`).
  - `CPlayer::ClearTeamMember` (`Player.cpp:390-396`), with leader 0, when a member leaves or the party ends.
- The world id is the controlled character's (`GetCtrlCha()->GetID()`), which is the ship when the member sails. The
  server sends no notice for the player's character then. Its leader id comes with the
  [switch BeginSee](view.md#characterbeginsee-504) of the dock, and that of the ship with the switch BeginSee of the
  launch.
- A change to a map of another game server makes a new `CPlayer` (`Character.cpp:406-462`, `Player.cpp:53`), so the
  EnterMap has leader id 0 for the player's character and the ships. After the map entry the group server sends the
  party again (`GroupServerApp::MP_SWITCH`, `GroupServerAppTeam.cpp:627`), and the notice names the controlled
  character. A party member who enters such a map on a ship, as in Forsaken City, has leader id 0 on the player's
  character until the dock, also when the party formed on land.

**Client**

- `PartyLeaderNoticeDecoder` returns `CharacterTeamLeaderChangedEvent(WorldId, TeamLeaderId)`.
- `WorldScene.ChangeTeamLeader` merges it into the character state's `TeamLeaderId` of that character, if it is in
  view (`Character.ChangeTeamLeader`, which also refreshes its nameplate). When it is the player's own character, every
  nameplate takes the new player state (`CharacterRegistry.ChangePlayer`), so the team rules show members in view by
  name and HP.
- A notice at sea changes the ship only. So the team rules of the nameplates, the minimap, the cursor and the attacks
  read the leader id of the character that the player controls (`WorldScene.ChangeNameplatePlayer`,
  `Nameplate.ControlledCharacter`, `MapPlayer`), as the original does (`GetMainCha()`, `SMallMap.cpp:743`,
  `UIHeadSay.cpp:488`).
- The nameplate team rules compare the leader id with the owner id of a character (`CharacterState.OwnerId`), so the
  ship of the leader is a leader too, and the own ship is the own relation.
- The party rows do not use it. The HUD leader is the first entry of the 5002 list, as in the original.

**Gaps**

- A notice for a character not in view is dropped; the character state gets its leader id from the next begin-see.

---

## Team fight ask (21)

**Type**

- C→S game, opcode 21 (`CMD_CM_TEAM_FIGHT_ASK`). Writer: `TeamFightAskRequest`
  (`Messages/Play/TeamFightAskRequest.cs`) through `FightAskEncoder`.

**Payload**

- `i8` type (`enumFIGHT_TEAM` 1 party fight, `enumFIGHT_MONOMER` 2 duel, `CompCommand.h:321-322`), `u32` target world
  id, `u32` target handle. Confirmed against the client send (`PacketCmd_CS.cpp:776-784`, `CS_TeamFightAsk`) and the
  server read (`CharacterPrl.cpp:880-886`).
- Checked live on 2026-11-12 with two `OpenPKO.Client.Cli` players on `garner`: out of the fight area a duel gave 00019
  "Please invite in designated range". In the fight area (2216, 2887) a party fight with no party gave 00025 "Not in
  party mode", and a duel with no Medal of Valor gave the Lua notice "Does not possess Medal of Valor. Unable to
  participate in challenge." So the server finds the target by the world id and the handle, and reads the type.

**Server**

- `CCharacter::Cmd_FightAsk` (`CharacterCmd.cpp:2277-2380`) checks in this order. Each refusal is a system notice
  (517, see [chat.md](chat.md#system-message-517)) to the inviter, with the `GM_CHARACTERCMD_CPP_*` text:
  - 00016 "Map does not process PK request, or relative map not initiated ": no fight map entry (`teampk`).
  - 00017 "Invalid Target !": the world id and the handle name no character.
  - 00018 "Dead status, can no operate": the inviter or the target is dead.
  - 00019 "Please invite in designated range": the inviter is not on a tile with `enumAREA_TYPE_FIGHT_ASK`.
  - 00020 "Target not in the invited range!": the target is not on such a tile.
  - 00021 "NPC!": the inviter or the target is not a player.
  - 00022 "Exceed invited range!": the target is more than 6 m away.
  - 00023 "Already have other invitations", 00024 "Target already has other invitation": an open challenge.
  - Type 1: 00025 "Not in party mode", 00026 "Target not in party mode". The server does not check that the inviter or
    the target leads its party.
  - Type 2: 00027 "No single PK in the same party".
  - Lua `check_can_enter_teampk` for the inviter (its own message) and for the target (00028 "Refuse the invitation").
- Else the server sends [SC_TeamFightAsk (543)](#team-fight-ask-notice-543) to both sides and starts the 30 s
  challenge timer.

**Client**

- `FightAskCommand(Kind, TargetWorldId, TargetHandle)` with `FightKind.PartyFight` (1) or `FightKind.Duel` (2).
- The Duel and Party fight entries of `PlayerMenu` send it with the world id and the handle of the target
  (`WorldScene`, `Hud.FightRequested`). The client does no other check.
- `OpenPKO.Client.Cli` sends it with the `fight duel|party <name>` step, for the nearest living character of that name in
  sight.
- **The original client** sends it from the player menu, entries `M VS M` (769) and `1 VS 1` (770)
  (`UIStartForm.cpp:1422-1433`), with `getAttachID()` and `lTag` of the target.

**Gaps**

- The Party fight entry does not check the stall of the inviter or the target: the client does not know the stall state.

---

## Team fight ask notice (543)

**Type**

- S→C game, opcode 543 (`CMD_MC_TEAM_FIGHT_ASK`). Reader: `TeamFightAskNotice` with `TeamFightMember`
  (`Messages/Play/TeamFightAskNotice.cs`, `Messages/Play/TeamFightMember.cs`). Decoder: `FightInviteDecoder`
  (`src/OpenPKO.Client.LegacyBridge/Play/FightInviteDecoder.cs`).

**Payload**

- The members of side 1, then the members of side 2, then `i8` side 1 count and `i8` side 2 count as the last two
  bytes. A member is `string` name, `i8` level, `string` class name (`g_GetJobName`), `u16` fight count, `u16`
  victory count. Side 1 is the inviter and the members of its party, the inviter first. Side 2 is the target and the
  members of its party, the target first.
- The reader takes the two counts from the end of the packet first, as the original client does with
  `ReverseReadChar` (`PacketCmd_SC.cpp:2384-2404`, `SC_TeamFightAsk`). Then it reads the members in order. Bytes
  between the last member and the counts throw `InvalidDataException`.
- The counts come from the party size, so each side has 5 rows at most. The original form has 5 rows for each side
  (`MEM_NUM`, `UIPKDialog.h:40-43`).
- The fight count and the victory count come from the Lua functions `Get_ItemAttr_Join` and `Get_ItemAttr_Win` (the
  Medal of Valor). With no such function the server writes 0.
- The packet has no fight kind.
- Checked live on 2026-11-12 with two `OpenPKO.Client.Cli` players, GM2 (level 8, Newbie) and GM3 (level 2, Cleric), both
  with a Medal of Valor, in the fight area of `garner`. After `fight duel GM3` both got `FightInvitedEvent` with GM2
  on the inviter side and GM3 on the target side, the right levels and classes, and 0 fights and 0 wins. A Decline of
  GM3 gave GM2 the notice "GM3Cancel PK request". After a second ask both answered yes, and both got `MapEnteredEvent`
  for `teampk` and a PK_CTRL with the Map and Guild flags.

**Server**

- `CCharacter::Cmd_FightAsk` (`CharacterCmd.cpp:2383-2536`) is the only writer. It writes the packet after all
  checks of [Team fight ask (21)](#team-fight-ask-21) pass:
  - Duel (type 2): to the inviter and to the target (`ReflectINFof` of both). Each side has one row.
  - Party fight (type 1): to all members of both parties (`SENDTOCLIENT2`) and again to the inviter and the target. A
    member with an open challenge (00023), off the fight area (00029 "Not in the range, can not accept invitation" on
    the inviter side, 00019 on the target side) or refused by `check_can_enter_teampk` gets a notice or nothing and no
    row. The packet still goes to that member, so a member can get an invite without its own row.
- The server starts a 30 s timer for each player with a row (`StartChallengeTimer`, `Player.h:119`). At the end
  `CPlayer::Run` sends the notice "Invite time out!" (`GM_PLAYER_CPP_00014`, `Player.cpp:1198-1207`) and clears the
  challenge.

**Client**

- `FightInviteDecoder` returns `FightInvitedEvent(InviterSide, TargetSide)` with `FightMember(Name, Level, ClassName,
  FightCount, WinCount)` rows.
- `WorldScene.OpenFightInvite` writes the game log line `fight invite of <inviter side names> against <target side
  names>`. The main character is the inviter when the first row of the inviter side has the name of the player's
  character. The inviter's client sends [Team fight answer (22)](#team-fight-answer-22) yes at once.
- The fight kind: the inviter takes the kind of its last `FightAskCommand`. An invited player sees Duel when each side
  has one row, else Party fight.
- `FightInviteWindow` (`Features/Combat`) opens in the centre of the screen and replaces an open invite. It shows both
  sides, the inviter side on the left, and counts down from 30 s. An invited player answers with Accept or Decline;
  Close, Esc and the end of the time send Decline. The inviter sees no buttons. The window also closes on the map change
  and on the death of the main character, with no answer.
- `OpenPKO.Client.Cli` keeps the newest open invite, party or fight, for the `accept` and `decline` steps.
- **The original client** (`stNetTeamFightAsk::Exec`, `NetProtocol.cpp:2836-2872`) drops the packet with no answer on
  `garner` when the main character is out of the tile box x 2194-2239, y 2872-2902. Our client has no such check: the
  server checks the area.

**Gaps**

- A party fight where only the two leaders pass the server checks has one row on each side. An invited player sees
  Duel.
- The client counts the 30 s from the arrival of the packet. The server notice "Invite time out!" comes at about the
  same time.

---

## Team fight answer (22)

**Type**

- C→S game, opcode 22 (`CMD_CM_TEAM_FIGHT_ASR`). Writer: `TeamFightAnswerRequest`
  (`Messages/Play/TeamFightAnswerRequest.cs`) through `FightAnswerEncoder`.

**Payload**

- `i8` answer: 1 yes, 0 no. The server reads `answer != 0` (`CharacterPrl.cpp:888-893`). The original client writes
  the same (`PacketCmd_CS.cpp:786-791`, `CS_TeamFightAnswer`).

**Server**

- `CCharacter::Cmd_FightAnswer` (`CharacterCmd.cpp:2539-2771`):
  - No open challenge: 00030 "No invitation". The inviter or the target is gone or has no challenge: 00031 "Invitation
    no longer exist". The player has no row: 00032 "Not within invitation".
  - No: the notice "<name>Cancel PK request" (00033) goes to the inviter and, for a party fight, to both parties. The
    challenge ends. No packet ends the invite window.
  - Yes: the server counts the answers. The inviter counts too, so the inviter must answer. When all players with a row
    said yes, it takes a free `teampk` copy (00034, 00035 "No free space, try later", 00036 "Space request full, try
    later") and checks each player again: alive (00037), in the fight area (00038), still in the party (00039) or in
    the invite (00040). With no player left on one side: 00041 "No one from the opposition can enter PK!". Else
    `begin_enter_teampk` moves each player to the copy with a normal map change.

**Client**

- `FightAnswerCommand(IsAccepted)`. `FightInviteWindow` sends it through `Hud.FightInviteAnswered`: Accept sends yes;
  Decline, Close, Esc and the end of the time send no. The inviter's client sends yes when the invite arrives.
- `OpenPKO.Client.Cli` sends it with the `accept` and `decline` steps when the newest open invite is a fight invite.

**Gaps**

- The answer names no invite. The server takes the open challenge of the player.
