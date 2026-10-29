# Skill packets

See [README.md](README.md) for the file path conventions.

## SkillBagSync (510)

`CMD_MC_SYNSKILLBAG` = `CMD_MC_BASE + 10`. Server to client.

**Type:** S→C game. Reader: `SkillBagSync` (`src/Top.Legacy.Protocol/Messages/Play/SkillBagSync.cs`). Decoder:
`SkillBagSyncDecoder` (`src/Top.Client.LegacyBridge/Play/SkillBagSyncDecoder.cs`).

**Payload.** Server: `SynSkillBag` (`Character.cpp:5429-5437`) writes the world id, then `WriteSkillbag`
(`CharacterPacket.cpp:101-166`), the same block as in [EnterMap](view.md#entermap-516). Original client:
`SC_SynSkillBag` (`NetIF.cpp:88`).

| Field | Type | Notes |
|---|---|---|
| worldId | u32 | `GetID()` of the main character |
| defaultSkillId | i16 | `m_sDefSkillNo`. `SkillRefresh` sets it from the equipment |
| syncType | u8 | `enumSYN_SKILLBAG_*`: ADD for a new skill, MODI for all other senders |
| skills | [SkillSlot](view.md#skillslot) list | Only the changed skills. On a boat, the default skill of the boat comes first |

**To:** self (`ReflectINFof`).

**Server: every sender**

| Site | Situation | syncType |
|---|---|---|
| `Character.cpp:804` (`SetEquipValid`) | The valid state of an equipped item changes (`CheckItemValid`) | MODI |
| `Character.cpp:4267` (`LearnSkill`) | A new skill | ADD |
| `Character.cpp:4276` (`LearnSkill`) | A skill changes its level | MODI |
| `CharacterCmd.cpp:899` (`Cmd_UseEquipItem`) | An item is equipped | MODI |
| `CharacterCmd.cpp:1224` (`Cmd_UnfixItem`) | An item is unequipped | MODI |
| `CharacterCmd.cpp:2249` (`Cmd_RemoveItem`) | An equipped item is removed | MODI |
| `CharacterCmd.cpp:2896` (`Cmd_ItemRepairAnswer`) | A repair changes the valid state of an equipped item | MODI |
| `CharScript.cpp:5570` (`lua_ClearFightSkill`) | A script removes one fight skill | MODI |
| `CharScript.cpp:5618` (`lua_ClearAllFightSkill`) | A script removes all fight skills | MODI |
| `FightAble.cpp:1660` (`SkillInBoat`) | The character goes on a boat | MODI |
| `FightAble.cpp:1718` (`SkillOutBoat`) | The character leaves a boat | MODI |

EnterMap carries the same block with syncType INIT (`CharacterCmd.cpp:217`), and our client reads its default skill
there (`MapEnteredEvent.DefaultSkillId`).

**Our client:**

- `SkillBagSyncDecoder` returns `DefaultSkillChangedEvent(WorldId, SkillId)` for each packet, also when the default
  skill did not change.
- `Top.Client.Cli` `PlayState` keeps the default skill from EnterMap and changes it on this event. The `attack` step
  casts it.
- The game client: `WorldScene.PlacePlayer` gives the EnterMap default skill to `PlayerAttack.DefaultSkillId`, and
  `WorldScene.ChangeDefaultSkill` changes it on this event when the world id is the player. A click on a monster casts
  it ([SKILL](actions.md#skill-2)).

**Gaps:**

- syncType and the skill list are read and dropped. The skills spec reads them.
- Server defect: `WriteSkillbag` stops early when a skill grid or its level data is missing (`CharacterPacket.cpp:148-153`).
  The skill count is then wrong, our reader throws at the packet end, and the packet is dropped with its default skill.
