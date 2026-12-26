# Skill packets

See [README.md](README.md) for the file path conventions.

## SkillBagSync (510)

`CMD_MC_SYNSKILLBAG` = `CMD_MC_BASE + 10`. Server to client.

**Type:** S→C game. Reader: `SkillBagSync` (`src/OpenPKO.Legacy.Protocol/Messages/Play/SkillBagSync.cs`). Decoder:
`SkillBagSyncDecoder` (`src/OpenPKO.Client.LegacyBridge/Play/SkillBagSyncDecoder.cs`), with `SkillBagMapper`
(`src/OpenPKO.Client.LegacyBridge/Play/SkillBagMapper.cs`).

**Payload.** Server: `SynSkillBag` (`Character.cpp:5429-5437`) writes the world id, then `WriteSkillbag`
(`CharacterPacket.cpp:101-166`), the same block as in [EnterMap](view.md#entermap-516). Original client:
`SC_SynSkillBag` (`NetIF.cpp:88`), then `CEquipMgr::SynSkillBag` (`UIEquipForm.cpp:639-737`).

| Field | Type | Notes |
|---|---|---|
| worldId | u32 | `GetID()` of the player's character, also on a ship |
| defaultSkillId | i16 | `m_sDefSkillNo`. `SkillRefresh` sets it from the equipment |
| syncType | u8 | `enumSYN_SKILLBAG_*` (`CompCommand.h:102-107`): INIT 0, ADD 1, MODI 2 |
| skills | [SkillSlot](view.md#skillslot) list | Only the changed skills. On a ship, the default skill of the ship comes first |

Each skill (`PacketCmd_SC.cpp:3396-3406`):

| Field | Type | Our `BagSkill` field |
|---|---|---|
| sID | i16 | `Id` |
| chState | u8 | `IsActive`: true when not 0 (`enumSUSTATE_INACTIVE` 0, `enumSUSTATE_ACTIVE` 1, `CompCommand.h:249-253`) |
| chLv | u8 | `Level`. 0 in ADD or MODI: the skill leaves the bag |
| sUseSP | i16 | `SpCost` |
| sUseEndure | i16 | `EnduranceCost` |
| sUseEnergy | i16 | `EnergyCost` |
| lResumeTime | i32 | `Cooldown`, in seconds (÷1000, ms to s) |
| sRange[0] | i16 | `Area.Shape` (`ERangeType`, `CompCommand.h:227-234`): 0 none, 1 line (`STICK`), 2 fan, 3 square, 4 circle |
| sRange[1-3] | 3 × i16 | Only when sRange[0] is not 0. See the area table |

The area values (`CastArea`), from the server range search (`SubMap::BeginSearchInRange`, `SubMap.cpp:979-1040`,
`Range.h:363-389, 526-535`). Distances are cm in the packet and metres in the event, angles are degrees:

| Shape | sRange[1] | sRange[2] | sRange[3] |
|---|---|---|---|
| Line | `Length`: from the caster to the end | `Width`: the width on each side of the line | not used |
| Fan | `Radius` | `Angle`: the full angle of the fan | not used |
| Square | `HalfSide`: the sides stay on the world axes | not used | not used |
| Circle | `Radius` | not used | not used |

**To:** self (`ReflectINFof`).

**Server: every sender**

| Site | Situation | syncType |
|---|---|---|
| `Character.cpp:804` (`SetEquipValid`) | The valid state of an equipped item changes (`CheckItemValid`) | MODI |
| `Character.cpp:4267` (`LearnSkill`) | A new skill | ADD |
| `Character.cpp:4276` (`LearnSkill`) | A skill changes its level, also after a [SkillUpgrade](#skillupgrade-11) | MODI |
| `CharacterCmd.cpp:899` (`Cmd_UseEquipItem`) | An item is equipped | MODI |
| `CharacterCmd.cpp:1224` (`Cmd_UnfixItem`) | An item is unequipped | MODI |
| `CharacterCmd.cpp:2249` (`Cmd_RemoveItem`) | An equipped item is removed | MODI |
| `CharacterCmd.cpp:2896` (`Cmd_ItemRepairAnswer`) | A repair changes the valid state of an equipped item | MODI |
| `CharScript.cpp:5570` (`lua_ClearFightSkill`) | A script removes one fight skill | MODI |
| `CharScript.cpp:5618` (`lua_ClearAllFightSkill`) | A script removes all fight skills | MODI |
| `FightAble.cpp:1660` (`SkillInBoat`) | The character goes on a ship | MODI |
| `FightAble.cpp:1718` (`SkillOutBoat`) | The character leaves a ship | MODI |

EnterMap carries the same block with syncType INIT (`CharacterCmd.cpp:217`).

Every skill bag carries the world id of the player's character, never of a ship: `SynSkillBag` runs on the player's
character at boarding, at leaving and in the learn and equipment calls (`FightAble.cpp:1660`, `1674-1683`,
`1715-1718`). The bag holds the land skills and the ship skills. At boarding `SkillRefresh` sets the land skills
inactive and the ship skills active (`Character.cpp:5170-5255`). The MODI of boarding lists only the changed skills, and
its first entry is the Cannon Shot (27), the default skill of the ship (`CharacterPacket.cpp:110-139`). The MODI of
leaving sets the land default skill again. Skill 27 has no icon, so the skill window shows no row for it and it cannot
go on the hotbar.

Live, 2026-11-02, `GM1`: `&skill 108,1,0` sent ADD with skill 108 (circle, radius 2.1 m, cooldown 5 s), and the
upgrade to level 2 sent MODI with radius 2.2 m. `&skill 66,1,0` for a skill that the character has sent MODI with an
empty skill list.

**Our client:**

- `SkillBagSyncDecoder` returns `SkillBagChangedEvent(WorldId, SyncType, DefaultSkillId, Skills)` for each packet.
  `EnterMapDecoder` puts the EnterMap block in `MapEnteredEvent.SkillBag`, the same event with syncType INIT and the
  world id of the character.
- The game client: `WorldScene.PlacePlayer` gives the EnterMap skill bag to `SkillBag.Change` and its default skill to
  `PlayerAttack.DefaultSkillId`. `WorldScene.ChangeSkillBag` does the same for this event when the world id is the
  player. A click on a monster casts the default skill ([SKILL](actions.md#skill-2)).
- `SkillBag` (`src/OpenPKO.Client/Features/Skills/SkillBag.cs`): INIT replaces all skills. ADD and MODI change the given
  skills in their place or add them at the end. Level 0 in ADD or MODI removes the skill. Each change raises
  `Changed`. `WorldScene` clears the bag at logout and at a character change.
- `OpenPKO.Client.Cli` `PlayState` keeps the default skill from EnterMap and from this event. The `attack` step casts it.
  The `upgrade-skill` step waits for the MODI of its skill.

**Gaps:**

- sRange[3] is not used by any shape and is dropped. sRange[2] of a square or a circle and sRange[3] of a line and a
  fan are dropped.
- A shape above 4 gives the area `None` and its values are dropped. A syncType above 2 changes nothing in `SkillBag`,
  as in the original (`UIEquipForm.cpp:729-732`).
- The original drops a skill that is not in its skill table, and a skill that does not show (`IsShow`,
  `UIEquipForm.cpp:666-673, 696, 719`). `SkillBag` keeps all skills. The skill window filters them.
- The original removes a skill at level 0 only in MODI (`UIEquipForm.cpp:721`). `SkillBag` removes it in ADD too.
- Server defect: `WriteSkillbag` stops early when a skill grid or its level data is missing (`CharacterPacket.cpp:148-153`).
  The skill count is then wrong, our reader throws at the packet end, and the packet is dropped with its default skill.

## SkillUpgrade (11)

`CMD_CM_SKILLUPGRADE` = `CMD_CM_BASE + 11` (`NetCommand.h:81`). Client to server.

**Type:** C→S game. Writer: `SkillUpgradeRequest` (`src/OpenPKO.Legacy.Protocol/Messages/Play/SkillUpgradeRequest.cs`).
Encoder: `UpgradeSkillEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/UpgradeSkillEncoder.cs`), from
`UpgradeSkillCommand(SkillId)`.

**Payload.** Original client: `CProCirculate::SkillUpgrade` (`ProCirculateCS.cpp:574-587`), from the "+" button of
the skill window (`CEquipMgr::_evtSkillUpgrade`, `UIEquipForm.cpp:604-610`).

| Field | Type | Notes |
|---|---|---|
| skillId | i16 | The skill to upgrade |
| addLevel | u8 | The original client and our encoder write 1 |

**Server** (`CharacterPrl.cpp:679-697`). No answer packet.

| Situation | Server reaction |
|---|---|
| Any addLevel | The server sets it to 1 (`CharacterPrl.cpp:685`) |
| The main character does not have the skill | System notice "Unable to upgrade skill without learning!" |
| The skill id is above `defMAX_SKILL_NO` or not in the skill table | System notice (`Character.cpp:4146-4161`) |
| The job, the level or the required skills do not permit the new level (`CanLearnSkill`) | Nothing to the client, only a server log line (`Character.cpp:4204-4209`) |
| Not enough skill points (`ATTR_TP` for fight and sail skills, `ATTR_LIFETP` for life skills) | System notice with the points that the character has and needs (`Character.cpp:4215-4243`) |
| The upgrade is done | The new points (`setAttr`), then [SkillBagSync](#skillbagsync-510) MODI with the skill, then AttributeSync REASSIGN to self with TP or LIFETP (`Character.cpp:4241-4287`) |

Live, 2026-11-02, `GM1`: `upgrade-skill 66` and `upgrade-skill 108` each got MODI with the new level, then
AttributeSync REASSIGN with `SkillPoints` one lower.

**Our client:**

- `OpenPKO.Client.Cli` step `upgrade-skill <skill id>` sends `UpgradeSkillCommand` and waits for the
  `SkillBagChangedEvent` MODI that holds the skill.
- The game client does not send it yet. The skill window sends it.

**Gaps:**

- A refused upgrade gives only a system notice, or nothing (`CanLearnSkill`). The client does not know that the
  upgrade failed.
