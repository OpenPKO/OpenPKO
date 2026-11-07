# Rate requests

## RequestDropRate (356) / reply (623) and RequestExperienceRate (357) / reply (624)

`CMD_CM_REQUEST_DROP_RATE` = `CMD_CM_ROLEBASE + 56` and `CMD_CM_REQUEST_EXP_RATE` = `CMD_CM_ROLEBASE + 57`
(`NetCommand.h:255-256`), client to server. `CMD_MC_REQUEST_DROP_RATE` = `CMD_MC_BASE + 123` and
`CMD_MC_REQUEST_EXP_RATE` = `CMD_MC_BASE + 124` (`NetCommand.h:393-394`), server to client. Our constants are
`Opcode.RequestDropRate`, `Opcode.RequestDropRateReply`, `Opcode.RequestExperienceRate` and
`Opcode.RequestExperienceRateReply` (`src/Top.Legacy.Protocol/Packets/Opcode.cs`).

**Payload.**

- Requests: empty. Our writer is `RateRequest` (`src/Top.Legacy.Protocol/Messages/Play/RateRequest.cs`).
- Replies: one `float`, 4 bytes in the byte order of the server CPU (little-endian), not in network order
  (`WPacket::WriteFloat`, `Packet.cpp:302-326`, copies the raw bytes). Our reader is `RateReply`
  (`src/Top.Legacy.Protocol/Messages/Play/RateReply.cs`), which reads it with `PacketReader.ReadFloat`.

**Server.** `CPlayer` command dispatch, to self:

- 356 (`CharacterPrl.cpp:1933-1942`): writes `GetDropRate()` of the controlled character (`GetPlyCtrlCha`, the ship
  at sea). `CCharacter::GetDropRate` (`Character.cpp:7682-7741`) = party bonus (1 + 0.025 for each member after the
  first) × state 49 (level 1: 2.0, level 2: 2.5, level 3: 3.25) × fairy bonus (fairy 231: + 0.025 × fairy level;
  fairy 681: + 0.02 × fairy level; only with state 173 or 174) × the global drop rate. A global rate of 0 gives 0.
- 357 (`CharacterPrl.cpp:1944-1953`): writes `GetExpRate()` of the main character. `CCharacter::GetExpRate`
  (`Character.cpp:7744`) = state 48 (2.0 / 2.5 / 5.0 / 10.0) × state 127 party fruit (× 1.5, or × 1.0 when a member
  is more than 4000 cm away) × fairy (237 or 681) × the global experience rate × the party share. With state 127 and
  a member too far, it also sends the system notice "Party members are too far away to receive bonuses from Party
  EXP Fruit!" (SystemInfo 517) before the reply.

No other site writes 623 or 624.

The original client sends both requests each time the player opens the monster info window
(`CStartMgr::FetchRates`, `UIStartForm.cpp:2221-2225`). It shows the window and fills it on the drop rate reply
(`SC_RequestDropRate`, `PacketCmd_SC.cpp:3300-3308`), so the experience row uses the experience rate of the previous
open. It stores the rates in `g_DropBonus` and `g_ExpBonus`.

**Client.**

- Alt + left click on a monster (`PlayerController.MonsterInfoRequested`) and Alt + click on a row of the Monsters
  tab of `NpcListWindow` (`HudScreen.MonsterInfoRequested`) call `WorldScene.OpenMonsterInfo`. It opens
  `MonsterInfoWindow` at once with the last received rates (1 before the first reply), then sends
  `RequestDropRateCommand` and `RequestExperienceRateCommand`. `RequestDropRateEncoder` and
  `RequestExperienceRateEncoder` (`src/Top.Client.LegacyBridge/Play/`) write the empty requests.
- `DropRateDecoder` gives `DropRateReportedEvent(Rate)` and `ExperienceRateDecoder` gives
  `ExperienceRateReportedEvent(Rate)`. `WorldScene` passes the rate to `HudScreen.SetDropRate` and
  `HudScreen.SetExperienceRate`. The window shows the loot chances and the experience again with the new rate.
- The system notice of 357 shows as a toast, as every SystemInfo does.

**Gaps.**

- None for the payload. A server that has no handler for 356 or 357 sends no reply; the window then keeps the last
  rates, or 1.
