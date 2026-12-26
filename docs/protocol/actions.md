# Action packets

See [README.md](README.md) for the file path conventions.

## NotiAction (508)

`CMD_MC_NOTIACTION` = `CMD_MC_BASE + 8`. Server to client.

**Header** (every writer, for example `MoveAble.cpp:911-914`):

| Field | Type | Notes |
|---|---|---|
| worldId | u32 | |
| packetId | u32 | The id from the last BeginAction of the character (`CharacterPrl.cpp:1991`). SKILL_TAR uses `SFire.ulPacketID`. |
| actionType | u8 | `EActionType`, see the table below |
| body | — | Depends on actionType |

**Original client reader:** `SC_CharacterAction` (`PacketCmd_SC.cpp:760-1201`), dispatched from `NetIF.cpp:68`.

**Our reader:** `ActionNotice.Read` (`src/OpenPKO.Legacy.Protocol/Messages/Play/ActionNotice.cs:31-45`) reads the header,
then looks up the body reader for the action type (`ActionNotice.cs:9-17`). Each action type has its own `ActionNotice`
subclass in `Messages/Play/`. Body readers are registered only for MOVE (1, `MoveNotice`), SKILL_SRC (3,
`SkillSourceNotice`), SKILL_TAR (4, `SkillTargetNotice`), LOOK (5, `LookNotice`), KITBAG (6, `KitbagNotice`),
ITEM_FAILED (15, `ItemFailedNotice`), LEAN (16, `LeanNotice`), CHANGE_CHA (17, `ChangeCharacterNotice`), SKILL_POSE
(21, `SkillPoseNotice`), PK_CTRL (22, `PkControlNotice`), BANK (26, `BankNotice`), KITBAGTMP (28,
`TemporaryKitbagNotice`), GUILDBANK (30, `GuildBankNotice`), REQUESTGUILDLOGS (32, `GuildBankLogPageNotice`) and
UPDATEGUILDLOGS (33, `GuildBankLogNotice`).
For all other types the body is not read and the result is an `UnreadActionNotice`, `ActionNoticeDecoder.Decode`
returns `null`, and the packet is dropped with a log (`GateListener.cs:47-51`).

### All action types

`EActionType`, `CompCommand.h:18-60`.

| Value | Name | Use | Sent as NotiAction | We read the body |
|---|---|---|---|---|
| 0 | NONE | – | no | – |
| 1 | MOVE | C→S and S→C | yes | **yes** |
| 2 | [SKILL](#skill-2) | C→S only | no | – |
| 3 | [SKILL_SRC](#skill_src-3) | S→C | yes | **yes** |
| 4 | [SKILL_TAR](#skill_tar-4) | S→C | yes | **yes** |
| 5 | LOOK | S→C (the C→S handler is commented out, `CharacterPrl.cpp:2443-2460`) | yes | **yes** |
| 6 | KITBAG | S→C | yes | **yes** |
| 7 | SKILLBAG | – | no. The skill bag goes in `CMD_MC_SYNSKILLBAG` (`Character.cpp:5429-5437`) | – |
| 8 | [ITEM_PICK](#item_pick-8) | C→S | no | – |
| 9 | [ITEM_THROW](#item_throw-9) | C→S | no | – |
| 10 | ITEM_UNFIX | C→S | no | – |
| 11 | ITEM_USE | C→S | no | – |
| 12 | ITEM_POS | C→S | no | – |
| 13 | [ITEM_DELETE](#item_delete-13) | C→S | no | – |
| 14 | ITEM_INFO | C→S. The original client has an empty S→C case (`PacketCmd_SC.cpp:1094`) | no writer found | – |
| 15 | ITEM_FAILED | S→C | yes | **yes** |
| 16 | [LEAN](#lean-16) | C→S, S→C relay | yes | **yes** |
| 17 | [CHANGE_CHA](#change_cha-17) | S→C | yes | **yes** |
| 18 | [EVENT](#event-18) | C→S | no | – |
| 19 | FACE | C→S, S→C relay | yes | no |
| 20 | [STOP_STATE](#stop_state-20) | C→S | no | – |
| 21 | [SKILL_POSE](#face-19-and-skill_pose-21) | C→S, S→C relay | yes | **yes** |
| 22 | [PK_CTRL](#pk_ctrl-22) | C→S and S→C | yes | **yes** |
| 23 | LOOK_ENERGY | S→C | yes | no |
| 24 | TEMP | C→S, S→C relay | yes | no |
| 25 | [SHORTCUT](#shortcut-25) | C→S | the writer `SynShortcut` exists (`Character.cpp:5308`) with **no call site** | – |
| 26 | [BANK](#bank-26) | C→S and S→C | yes | **yes** |
| 27 | [CLOSE_BANK](#close_bank-27) | C→S | no | – |
| 28 | KITBAGTMP | S→C | yes | **yes** |
| 29 | [KITBAGTMP_DRAG](#kitbagtmp_drag-29) | C→S | no | – |
| 30 | [GUILDBANK](#guildbank-30) | S→C | yes | **yes** |
| 31 | [REQUESTGUILDBANK](#requestguildbank-31) | C→S | no | – |
| 32 | [REQUESTGUILDLOGS](#requestguildlogs-32-and-updateguildlogs-33) | C→S and S→C reply | yes | **yes** |
| 33 | [UPDATEGUILDLOGS](#requestguildlogs-32-and-updateguildlogs-33) | C→S and S→C reply | yes | **yes** |

Every NotiAction writer in the server is one of the `WRITE_CHAR(.., enumACTION_*)` sites in the sections below.

### MOVE (1)

**Payload.** Server: `MoveAble.cpp:915-918`, `:950-953`. Original client: `PacketCmd_SC.cpp:776-786`.

| Field | Type | Notes |
|---|---|---|
| sState | i16 | Bit flags `EMoveState` (`CompCommand.h:176-185`): ON 0, ARRIVE 0x01, BLOCK 0x02, CANCEL 0x04, INRANGE 0x08, NOTARGET 0x10, CANTMOVE 0x20 |
| sStopState | i16 | Only if sState is not 0. `EExistState` (`CompCommand.h:202-216`). For a player it is always `enumEXISTS_WAITING` = 1, the default of `Cmd_BeginMove` (`Character.h:168`). An AI move can pass another value (`Action.cpp:303-306`). |
| points | sequence | `u16` byte length, then `{i32 x, i32 y}` in centimetres. Always at least 2 points (`MoveAble.cpp:787-788`). |

**Writers:** `NotiMovToEyeshot` (`MoveAble.cpp:908-941`) sends to the eyeshot with the owner. `NotiSelfMov`
(`MoveAble.cpp:943-976`) sends to self only, so a monster gets nothing from it.

**Situations.** `AttemptMove` (`MoveAble.cpp:683-806`) computes the state.

| Site | Situation | sState | To |
|---|---|---|---|
| `MoveAble.cpp:471` (`BeginMove`) | A move to a target starts, and the target does not exist | NOTARGET (plus CANCEL if a stop was queued, `:456-457`) | self |
| `:484` | A move to a target starts, and the actor is already in range. Both points are the current position (`:483`) | INRANGE | self |
| `:494` | Move is forbidden (`enumACTCONTROL_MOVE` off) | CANCEL | self |
| `:503` | `ATTR_MSPD == 0` | CANTMOVE | self |
| `:516` | First step of a new move. The step covers the heartbeat (300 ms for a player, 600 ms otherwise, `:374-380`) plus the ping (`:509-512`) | ON, or ARRIVE / BLOCK / INRANGE if the first step ends the move | eyeshot |
| `:532` | The first step moved nothing (`ulElapse == 0`) | result of `AttemptMove` | self |
| `:588` (`OnMove`) | A stop was requested (`chRequestState == 1`): EndAction, a new move queued by `Cmd_BeginMove`, or move forbidden during the move (`:557-562`). The server first walks the remaining pre-moved distance | CANCEL (plus what `AttemptMove` adds) | eyeshot |
| `:609` | The move target disappeared during the move | NOTARGET | eyeshot |
| `:653` | Each heartbeat step during the move | ON, or the end state: ARRIVE (last point), BLOCK (obstacle, `:744-747`), INRANGE (`:737-740`) | eyeshot |

**Our handling**

- `MoveInfo.Read` (`Messages/Play/MoveInfo.cs:30-46`) reads the state, the stop state if the state is not 0, and the
  points.
- `ActionNoticeDecoder.DecodeMove` (`ActionNoticeDecoder.cs:46-58`) makes
  `CharacterMovedEvent(worldId, points, (MoveStates)state, stopState)`. `MoveStates`
  (`src/OpenPKO.Client.Messages/Play/Data/MoveStates.cs`) matches `EMoveState`. Zero points give `null`. The server never
  sends zero points.
- The subscriber is `WorldScene.MoveCharacter` (`src/OpenPKO.Client/Features/World/WorldScene.cs`).
  - **Own character:** `PredictedMotion.Correct` (`PredictedMotion.cs:147-174`).
    - It keeps the last point as the server position and resets the 3 s answer timeout.
    - BLOCK or CANTMOVE: `AbandonMove`, which snaps to the server position.
    - Otherwise it snaps back if the drift is more than 20 m. During an attack, INRANGE starts the fight: the attack
      waits for its end in SKILL_SRC, and the answer timeout stops until a stop is sent. INRANGE is a bit test, so
      INRANGE with CANCEL counts as in range. If the local walk still runs or ended more than 0.8 m from the server
      position, the character walks to the server position. On any other state that is not 0 it calls
      `AcceptServerEnd`: a pending move or attack is sent, and on CANCEL it walks to the server position.
    - During an attack, each state that is not 0 goes to `PlayerAttack` through `PredictedMotion.AttackWalkEnded`.
      ARRIVE or BLOCK with no other bit sends a new attack.
  - **Other characters:** `CharacterRegistry.MoveAlong`, then `ServerMotion.MoveAlong` (`ServerMotion.cs:33-53`). It
    snaps if the gap is more than the snap distance. Otherwise it appends the points. It sets
    `IsPathOpen = (state == None)`.
- `StopState` is in the event, but no subscriber reads it.

### SKILL_SRC (3)

**Type:** S→C game, NotiAction 508, action 3. Reader: `SkillSourceNotice` (`Messages/Play/SkillSourceNotice.cs`)
with `SkillStateLevel` (`Messages/Characters/SkillStateLevel.cs`) for the state block. The attribute block is
`CharacterAttribute.ReadList`.

**Payload.** Server: `FightAble.cpp:592-667`, `:712-781`. Original client: `PacketCmd_SC.cpp:850-904`.

| Field | Type | Notes |
|---|---|---|
| fightId | u8 | |
| angle | i16 | |
| sState | i16 | `EFightState` (`CompCommand.h:187-200`) |
| stopState | i16 | Only if sState is not ON. `enumEXISTS_WITHERING` if the DIE bit is set, else `m_SFightInit.sStopState` |
| skillId | i32 | |
| skillTime | i32 | Attack speed or resume time |
| tarType | u8 | 1: `i32 targetId, i32 x, i32 y`. 2: `i32 x, i32 y` |
| execTime | i16 | |
| attrCount | i16 | then `{u8 id, i32 value}` × attrCount |
| stateCount | u8 | then `{u8 id, u8 lv}` × stateCount |

**Writers:** `NotiSkillSrcToEyeshot` (eyeshot) and `NotiSkillSrcToSelf` (self).

**Situations**

| Situation | sState | To |
|---|---|---|
| Not a fight entity (`FightAble.cpp:121-122`) | OFF | self |
| Skill that is not plain in `BeginFight` (`:199-200`) | OFF | self |
| Target out of range at begin (`:217-218`) | TARGET_OUT | self |
| Target does not exist at begin (`:173-175`) | TARGET_NO | eyeshot |
| Skill no longer allowed during the fight (`:242-243`) | CANCEL | eyeshot |
| The client asked for a stop: EndAction, then `DesireFightEnd` (`:255-257`) | CANCEL | eyeshot |
| Target gone during the fight (`:267-269`) | TARGET_NO | eyeshot |
| Target left range (`:283-284`) | TARGET_OUT | eyeshot |
| Not enough SP or energy (`:1296-1297`, `:1324-1325`) | adds NO_EXPEND | eyeshot |
| The `szUse` script set NO_EXPEND (`:1357-1359`) | NO_EXPEND | eyeshot |
| Each successful cast on a point (`:1431`, `:1446`) | ON, or STOP for a one-shot skill | eyeshot |
| Each successful cast on an entity (`:1508`) | ON or STOP | eyeshot |
| Entity target missing (`:1488-1489`) | TARGET_NO | eyeshot |
| Target not legal (`:1498-1499`) | TARGET_IMMUNE | eyeshot |
| Target died from a range skill (`:1410-1411`) or a single-target skill (`:1552-1553`) | TARGET_DIE | eyeshot |

A tarType that is not 1 or 2 writes no target fields. The stop after a kill has tarType 0.

**Our client:**

- `ActionNoticeDecoder.DecodeSkillSource` returns `CharacterCastEvent(WorldId, FightId, SkillId, SkillTime, TargetId,
  TargetPosition, FightState, Attributes, SkillStates)`. `SkillTime` is skillTime in milliseconds as a `TimeSpan`.
  `TargetId` is set only for tarType 1, `TargetPosition` (metres) for tarType 1 and 2. `FightState` is
  `FightStates` (`src/OpenPKO.Client.Messages/Play/Data/FightStates.cs`), a flags type that matches `EFightState`, so a
  state is a bit test: CANCEL with TARGET_DIE has both bits. The attributes go through `ChangedAttributesMapper`. The
  skill states go to `CharacterSkillState(Id, Level)` with no time. A state count larger than the bytes left reads
  each missing byte as 0, and id 0 is skipped (`SkillStateLevel.ReadList`).
- `WorldScene.FollowCast` queues the skill states as a `Cast` list of the caster: on the next frame they add and
  change states and remove nothing (see [skill-states.md](skill-states.md#the-state-list-in-the-client)).
- `WorldScene.FollowCast` applies the attacker attributes of each cast through `ChangeCharacterAttributes`, as
  `CAttackRepSynchro` does (`NetProtocol.cpp:784-797`, `:829-845`).
- Each `Character` has one `CharacterAttack` child node: the running attack of that character, with its swing, its hit
  triggers and its loop time, for the main character and for other characters. It leaves with the character, and
  then all its hits show at once.
- `PlayerAttack.FollowFight` reads the own cast. `CharacterAttack.ChangeFight` sets the fight id of the open attack in
  the hit queue (`HitQueue.SetFight`), so a hit of another fight shows on the next frame, as `FindHarm(byFightID)` does
  (`NetProtocol.cpp:1035`). ON counts as a fight for the send guard. A state that is not ON ends
  the fight in `PredictedMotion.EndAttack`, which sends a pending move or attack. TARGET_OUT, STOP and NO_EXPEND, with
  no other bit, send a new attack from the new server position. Any other state ends the attack when no hit of the main
  character waits in the hit queue and no swing plays. Then `PlayerAttack` plays the waiting pose. While hits wait, the
  character ends its walk and swings, as `CAttackState::FrameMove` does (`STAttack.cpp:669-733`), and a looped skill
  swings again, as `CWaitAttackState::ActionEnd` does (`STAttack.cpp:342-392`).
- `CharacterAttack.Follow` reads the cast of another character, as `NetActorSkillRep` does
  (`NetProtocol.cpp:743-852`).
  A cast with the fight id of the running attack changes its skill time, and a state that is not ON ends the attack
  after its swing (`CActionState::ServerEnd`, `STStateObj.h:22`). A cast of a new fight with ON or STOP
  (`g_IsValidFightState`, `CommFunc.h:256-259`) starts an attack (`CWaitAttackState`): the character turns to the
  target and swings when the turn ends (`_StartActor`, `FrameMove`, `STAttack.cpp:135-160`, `:394-411`). A ship does
  not turn. It swings with the skill time of the cast and plays the cast effects and the projectile. A cast of a new fight
  with a failure state applies only the attributes. A new fight ends the old attack at once; the original queues the new state after
  the old one.
- `OpenPKO.Client.Cli` reads it in the `attack` step: an own cast with a state that is not ON and has no TARGET_DIE bit
  stops the step.

**Confirmed live on 2026-10-28** (`GM1` in `OpenPKO.Client.Cli`, a Bandit 93 made with `&summon 93`): an attack start,
the attack start of the Bandit on `GM1` and the stop after the kill are pinned in `ActionNoticeTests`. The stop after
the kill had state TARGET_DIE, stop state 1 and tarType 0. No attack start in the run carried attributes or states.

**Gaps:**

- angle, stopState and execTime are read and dropped.
- Attacker attributes other than the ids that `ChangedAttributesMapper` maps (see [attributes.md](attributes.md#our-handling)) are dropped.
- The swing of the main character starts on the click, not on SKILL_SRC.
- A cast with no target character (tarType 2) plays the swing but no cast effect and no hit effect.

### SKILL_TAR (4)

**Type:** S→C game, NotiAction 508, action 4. Reader: `SkillTargetNotice` (`Messages/Play/SkillTargetNotice.cs:36-53`)
with `SkillFire` (`SkillFire.cs`) for the fight id, the source, the skill and the execution time, `FightResult`
(`FightResult.cs`) for the target and the source block and `SkillStateSync` (`SkillStateSync.cs`) for the optional state
blocks. Unlike the original client, it reads the full packet, also the source states.

**Payload.** Server: `FightAble.cpp:828-873`.

| Field | Type | Notes |
|---|---|---|
| fightId | u8 | |
| targetFightState | i16 | |
| crit | u8 | |
| miss | u8 | |
| beatBack | u8 | If 1: `{i32 x, i32 y}` follows |
| srcId | i32 | |
| srcX, srcY | i32, i32 | |
| skillId | i32 | |
| tarInfo1, tarInfo2 | i32, i32 | |
| execTime | i16 | |
| target attributes | `WriteAttr` (`:1192-1209`) | `u8 synType` (3, ATTACK), `i16 n`, `{u8 id, i32 v}` × n |
| hasStates | u8 | If 1: `WriteSkillState` (`:1170-1190`): `u32 tick`, `u8 n`, `{u8 id, u8 lv, u32 duration, u32 start}` × n |
| hasSrc | u8 | If 1: `i16 srcFightState`, `WriteAttr` for the source, `u8 hasSrcStates`, `[WriteSkillState]` |

The original client reads up to the source attributes and stops there (`PacketCmd_SC.cpp:926-1034`, early `break` at
`:1011-1012`).

**Situation:** `SkillTarEffect` (`FightAble.cpp:355-470`, send at `:452`) runs once for each target hit. Callers: the
single-target path (`:1533`) and `RangeEffect` (`:1390`), which serves range skills and delayed or projectile skills
through `g_CTimeSkillMgr`.

**To:** the eyeshot of the target.

**Normal combat HP changes reach the client here, not in AttributeSync.** See [attributes.md](attributes.md).

**Our client:**

- `ActionNoticeDecoder.DecodeSkillTarget` returns `CharacterHitEvent(WorldId, SourceId, SkillId, Target, Source,
  IsCritical, IsMissed, KnockBackPosition)`. `FightId` comes from the packet. `Target` and `Source` are
  `HitResult(IsDead, Attributes, SkillStates)`; `Source` is `null` when the packet has no source block (a skill on
  itself). `IsDead` is the `enumFSTATE_DIE` bit (`0x0100`, `FightResult.DeadState`) of that side's fight state. The
  knock-back position is in metres (`MapPointMapper`). The attributes go through `ChangedAttributesMapper`, the same
  ids as AttributeSync. The skill states of the target block go to `CharacterSkillState(Id, Level)` with no time.
  `Target.SkillStates` is `null` when the packet has no target state block. `Source.SkillStates` is always `null`:
  the source state block is read and dropped, as the original. Every SKILL_TAR makes an event, also a miss with no
  attribute change.
- `WorldScene.ApplyHitResult` applies the target states as a `Hit` list at the hit trigger, after the HP and before the
  death (see [skill-states.md](skill-states.md#the-state-list-in-the-client)).
- `WorldScene.ApplyHit` ignores a hit on a character that is not in view, as the original does
  (`NetProtocol.cpp:1018-1023`). It puts each other hit in the hit queue (`HitQueue`) of the attacker. The hit trigger
  of the skill (`impact.trigger`) releases the queue: the pose start, the `hit` animation event, the pose end or the
  projectile impact. `CharacterAttack` gives the pose events and the impacts of its character. A hit shows on the next
  frame when its attacker has no open attack of its skill and fight, when it comes after the last trigger of a pose and
  no looped pose plays, or when it waited `WorldScene.HitWaitLimit` (1.5 s). When the attacker goes out of view or its
  attack ends, all its hits show at once, with no hit effect. When the attacker is not in view and the skill has the
  `projectile` trigger, the target plays the projectile from the source position (`SkillFire.SourcePosition`), 0.5 m
  over the target dummy height, and the hit waits for its impact (`HitQueue.Hold`, `Character.PlayIncomingProjectile`),
  as `NetActorSkillEff` does (`NetProtocol.cpp:1037-1088`). The hit effect plays on the target and the ground effect
  at the target position. When two or more hits wait at the pose end of a looped
  skill with two or more actions, the next swing takes `skill time × (1 − hits / 16)`, not less than 1 ms
  (`STAttack.cpp:372-385`). A looped skill with one action keeps its skill time (`:173`).
- At the trigger, `Character.PlayImpact` plays the hit effect on the target and the ground and water effects at the
  attack point, on the ground height of the map, as `CHitRepresent::Exec` does (`EffDelay.cpp:15-25`). The attack
  point is the target position of the last SKILL_SRC of the attack, or the position of the target character when no
  SKILL_SRC came.
- `WorldScene.ShowHits` applies the target result, then the source result to the character with the source id,
  through `ApplyHitResult`. The source is dead when the hit kills it, for example with reflected damage
  (`FightAble.cpp:407-410`); the original then also runs `ChaDied` for the attacker (`NetProtocol.cpp:963-976`).
- `ChangeCharacterAttributes` (`WorldScene.cs:705-739`), which AttributeSync uses too, changes the attributes of the
  character in view (`Character.ChangeAttributes`), so the nameplate shows the new HP. For the player it refreshes the
  player frame (`Hud.SetPlayer`). A move speed change goes to the motion of the character, also from a hit. For a party
  member with vitals, `ApplyHitResult` changes the HP on the party frame (`PartyManager.ChangeHp`,
  `PartyManager.cs:43-47`). The original client does not do this; it waits for the next PartyMemberVitals 519 (1 s).
- A dead target that is not already dead gets `Character.Die` (`Character.cs:134-145`): life state `Dying` (server
  WITHERING, 5), the walk in progress stops (`CharacterMotion.Stop`), pose 17 (`POSE_DIE`) once, then pose 39
  (`POSE_FALLDOWN`) once, which holds its last frame (the `AnimationEvent` handler in `Character.Create`,
  `Character.cs:91-97`). A rig with no clip for pose 17 goes to pose 39 at once. This is `CReadyDieState`
  (`STReadyDie.cpp:63-95`). While dead, `Character.PlayAction` plays nothing, `CharacterMotion.Walk` and `Append` take
  no path, so a stop or a run does not stand the body up, and `PredictedMotion` does not start a move for the player
  (`PredictedMotion.CanMove`, `PredictedMotion.cs:82`).
- A hit that kills the main character kills it in `WorldScene.ApplyHit`, when the hit comes, as the original does
  (`NetProtocol.cpp:1101-1108`). Other characters die when their hit shows.
- For the main character, `ApplyHit` (and `ChangeAttributes` for a sync with HP ≤ 0, see
  [attributes.md](attributes.md)) logs `main character died` and emits the `WorldScene.PlayerDied` signal. This is the
  `CStartMgr::MainChaDied` call (`STReadyDie.cpp:37`). `WorldScene.ShowDeathPrompt` opens the death window on it
  (see [respawn.md](respawn.md#the-death-window)).
- A character that comes into view with life state `Dying`, `Reviving` or `Dead` (server WITHERING 5, RESUMEING 6 or DIE
  7) shows pose 39 at once (`Character._Ready`, `Character.cs:112-124`; `CharacterState.IsDead` with the
  `CharacterLifeState` enum), as the original does in BeginSee (`NetProtocol.cpp:619-623`).

**Confirmed live on 2026-10-18** (`GM6` in the client, `GM7` in `OpenPKO.Client.Cli`, Big Scorpion 247 made with
`&lua_all CreateChaNearPlayer(GetPlayerByName("<name>"), 247)`):

- Each scorpion hit gave one SKILL_TAR with skill 25, type ATTACK and only HP (id 1) in the target block. The player
  frame and the nameplate showed the new HP.
- The last hit had the DIE bit, and HP below zero (-11 and -7 in two runs). One hit and one kill from this check are
  pinned in `tests/fixtures/packets/skill-target-scorpion-hit.hex` and `skill-target-scorpion-kill.hex`: fight state `0x0010` on a hit, a
  source block with no attributes, and the skill target pair (`lTarInfo1` = the target world id). The client logged `main character died`,
  the player frame showed the dead style, and the body played the die pose and stayed down. A click on the ground did
  not move it.
- A dead character that came into view (the dead `GM7` called `GM6` with `&call`) showed the fall-down pose at once.
- `&lua_all Hp_Endure_Dmg(GetPlayerByName("<name>"), 10000000)` sends **no SKILL_TAR and no AttributeSync**. It calls
  `SetCharaAttr` (`functions.lua:146-151`, then `SetChaAttr`), which changes the server value only. HP was
  -19999952 on the server, and the character stayed alive and standing in both clients for 17 s with no packet about
  it. So this command does not kill, and the client cannot show a death from it.

**Gaps:**

- The player's own SP change after a cast also comes in AttributeSync ATTACK (`FightAble.cpp:459`).
- The source skill states are read and dropped, as the original. The times of the target states are dropped.
- The attribute sync type of the target block (always 3, ATTACK) is read and dropped.
- Target attributes other than the ids that `ChangedAttributesMapper` maps (see [attributes.md](attributes.md#our-handling)) are dropped.
- `SkillFire` (the skill target pair `lTarInfo1`, `lTarInfo2` and the execution time) is read and dropped, except the
  fight id, the source id, the source position and the skill id.
- Damage numbers, crit text, miss text, hit effects, knock-back motion and the death effect (`sDieEff`), the fly-off arc
  and the corpse fade (`nDiedBehave`) are not shown.
- Nothing brings a dead character back up yet. Respawn is #167.
- The original queues a hit behind earlier packets for the same character (`HMSynchroObj.cpp:54-90`). We apply it at
  once.

### LOOK (5)

**Payload.** Server: `WriteLookData` (`CharacterPacket.cpp:302-486`). Original client: `ReadChaLookPacket`
(`PacketCmd_SC.cpp:3485-3569`). This is the [LookInfo](view.md#lookinfo) block.

- `u8 synType`: `ESynLookType` (`CompCommand.h:109-113`). SWITCH 0, CHANGE 1.
- `i16 typeId`
- `u8 isBoat`
  - **Ship (1):** `i16` posId, boatId, header, body, engine, cannon, equipment. Only for a ship that a player controls
    (`:328-338`).
  - **Human (0):** `i16 hairId`, then 34 links (`enumEQUIP_NUM`). Each link starts with `i16 id, u32 dbId, i16 needLv`.
    If id is 0, nothing more follows.
    - SWITCH then has: `i16` num, endure[0], endure[1], energy[0], energy[1]; `u8` forgeLv, valid, tradable;
      `i32` expiration; `u8 hasDb`. If hasDb is 1: `i32 forge, i32 instId, u8 hasAttr`, and `{i16 id, i16 v}` × 5 if
      hasAttr is 1.
    - CHANGE then has: `i16 endure[0], i16 energy[0], u8 valid, u8 tradable, i32 expiration`.

**CHANGE: the server writes 2 bytes for an unchanged slot.**

- In CHANGE mode the server writes **only `i16 0`** (2 bytes) for a slot that did not change
  (`CharacterPacket.cpp:429-436`). It does the same for a null look (`:313-317`) and in the blind-chaos branch
  (`:354-361`).
- Most senders call `SetLookChangeFlag()` first (default `false`, `Character.h:619`; `Character.cpp:887-897`), so most
  slots are unchanged. Only the hair change sets all flags (`CharacterPrl.cpp:2687`), and it sends SWITCH. A slot that
  changed to empty would write 8 bytes (`i16 0, u32 dbId, i16 needLv`); no CHANGE sender makes one.
- The original client reads `id + dbId + needLv` (8 bytes) for every slot (`PacketCmd_SC.cpp:3515-3517`). It reads past
  the slot and gets wrong values for the rest of the packet.
- `ItemGrid.ReadLink` reads only the `i16 0` for an empty slot in CHANGE mode, and `ItemGrid.WriteLink` writes only
  that. An unchanged slot reads as an empty link.
- Confirmed live on 2026-10-19: a Sentry Crab hit on GM6 sent a 99-byte CHANGE look: hair 2000, link 0 is item 1115
  with endure 19995 and energy 7000, and 33 links of `0000`. It is pinned in
  `tests/fixtures/packets/look-change-durability.hex`. Before the fix, the reader threw at the packet end and the client
  logged `the handler for packet 508 failed` after hits.

**Situations**

- **SWITCH (0), to the eyeshot with the owner.** `SynLook(enumSYN_LOOK_SWITCH)` (`Character.cpp:5320-5337`). It sends
  only if at least one slot has its change flag set (`:5322`).
  - Equip an item: `Cmd_UseEquipItem` (`CharacterCmd.cpp:906`)
  - Unequip: `Cmd_UnfixItem` (`CharacterCmd.cpp:1233`)
  - `Cmd_RemoveItem` when equipment changed (`CharacterCmd.cpp:2258`)
  - Item repair accepted: `Cmd_ItemRepairAnswer` (`CharacterCmd.cpp:2905`)
  - Hair change (`CharacterPrl.cpp:2709`)
  - Lua `SynLook` (`Expand.h:26-31`) and Lua `EquipItem` (`Expand.h:58-72`), registered at `Expand.h:7841-7842`
- **SWITCH, blind-chaos variant.** When `g_Config.m_bBlindChaos` is on, the character is a player and the map is the
  chaos map, the five C++ sites use `SynLook(LOOK_SELF, true)` (`Character.cpp:5340-5363`): `CharacterCmd.cpp:904,
  1231, 2256, 2903` and `CharacterPrl.cpp:2707`. Two packets go out:
  - LOOK_SELF to self
  - LOOK_OTHER to the eyeshot **without** the owner. Equipment ids are replaced by chaos gear, and hasDb is 0.

  The original client ignores LOOK for other characters on the PK-silver map (`PacketCmd_SC.cpp:1073`).
- **CHANGE (1), to self only.** Durability, energy and valid-flag refresh.
  - `SetEquipValid` with sync (`Character.cpp:811`)
  - `AddSkillState` with notice: `Character.cpp:4595` for the target, `:4601` for the source
  - `SkillTarEffect`: `FightAble.cpp:454` for the target main character, `:462` and `:467` for the source
  - `SkillExpend`, on every player cast (`FightAble.cpp:1365`)
  - `OnSkillState` ticks: `FightAble.cpp:2484` for the state source, `:2507` for self
  - `RemoveOtherSkillState`, when boarding or leaving a ship (`FightAble.cpp:2531`)
- **Ship branch:** it runs only when `SynLook` runs on a player ship. No C++ site that does this was confirmed.

**Our handling**

`LookInfo.Read` (`LookInfo.cs:73-97`) reads the layout above (`FullSync` = 0, `ItemDataSync` = 1).
`ActionNoticeDecoder.DecodeLook` (`ActionNoticeDecoder.cs:29-44`) picks one of three paths:

1. **Ship:** `ShipLookChangedEvent` (shipId, header, engine; `CharacterStateMapper.cs:74-82`). Subscriber
   `WorldScene.ChangeShipLook` (`WorldScene.cs:92, 361-367`), then `Character.ChangeShipLook` (`Character.cs:122-132`),
   which rebuilds the ship parts. If the character is not a ship model, it logs and ignores the change.
2. **CHANGE (`IsItemDataSync`):** `FairyMapper.ToFairyConditionChangedEvent` (`FairyMapper.cs:42-54`). It uses only
   link 16 (`enumEQUIP_FAIRY`), and only when that link is valid: stamina = `endure[0] / 50`, growth = `energy[0]`.
   All other slots are dropped. With no valid fairy it returns `null`. Subscriber `WorldScene.ChangeFairyCondition`
   (`WorldScene.cs:91, 346-359`), then `Character.ChangeFairyCondition` (`Character.cs:91-101`), which updates the
   fairy only if the item id matches. For the own character it also refreshes the HUD.
3. **SWITCH:** `CharacterLookChangedEvent(hairId, 34 equipment ids, fairy)` (`CharacterStateMapper.cs:52-72`).
   Subscriber `WorldScene.ChangeLook` (`WorldScene.cs:90, 331-344`), then `Character.ChangeLook` (`Character.cs:84-89`)
   and `CharacterBody.ChangeLook` (`CharacterBody.cs:157-179`), which dresses the model again and reloads clips if the
   stance changed. For the own character it also refreshes the HUD.

   The look also carries the durability (endure[0] / 50) and the forge parameter (0 when hasDb is 0) of each link
   (`CharacterStateMapper.ToCharacterLook`). `Character.ShowItemEffects` plays from them, as the original
   `CCharacter::UpdataItem` (`Character.cpp:1873-1907`) and `CSceneItem::SetForgeEffect` (`SceneItem.cpp:421-500`)
   do: the equipped effect of the wing, cloak, fairy (or fairy apparel), rear fairy and glow apparel links while the
   link has durability left, and the refine effect of the forge parameter on the right and left hand items.

   The same event carries `Equipment`: the 34 links as `BagItem`s, from `EquipmentMapper.ToEquipment`
   (`EquipmentMapper.cs:10-27`). A link with id 9999 (`enumEQUIP_BOTH_HAND`, the other hand of a two-handed item) or
   9998 (`enumEQUIP_TOTEM`, a link a body item also takes) is no item and maps to `null`. The original equip form clears
   a 9999 link (`UIEquipForm.cpp:1055-1078`). For 9998 it finds no item record, logs and keeps the old cell content
   (`:1064-1068`); showing it empty is our choice. `WorldScene.ChangeLook` (`WorldScene.cs:369-372`) first gives the
   event to `CharacterInventory.ChangeEquipment` (`CharacterInventory.cs:55-61`). It replaces all 34 equipment slots
   when the world id is the player's, and ignores other characters. Then the Inventory window shows the change. This is
   the original's `g_stUIEquip.UpdataEquip`, which runs for the main player on SWITCH only
   (`NetProtocol.cpp:1468-1476`).

   Confirmed live on 2026-09-28: the use action (11) of the Newbie Vest from bag slot 2 gave a SWITCH look for `T1`,
   and the Inventory's body slot changed from 4308 to 289.

We do not apply the PK-silver filter of the original client.

**Gaps (equipment).**

- CHANGE does not change the equipped effects: a durability that a CHANGE carries does not start or stop them. Only
  the next SWITCH does. What the original does with CHANGE durability for these effects is not checked.
- CHANGE does not get to the Inventory. The original copies endure[0], energy[0], valid, tradable and expiration into
  the equipped items (`UpdataEquipData`, `UIEquipForm.cpp:796-823`). Our equipped items keep the values of the last
  SWITCH, so a tooltip (ticket 05) would show old durability.
- The original equip form hides head, face, body, glove or shoes when the item id is the character's default skin part
  (`sSkinInfo`, `UIEquipForm.cpp:825-836`). We do not. The server does not write skin ids into the links (no
  `sSkinInfo` in `sources/Server`), and the capture of `T1` carried none.

### KITBAG (6), KITBAGTMP (28), BANK (26), GUILDBANK (30)

**Payload:** `WriteKitbag` (`CharacterPacket.cpp:168-233`). Original client: `ReadChaKitbagPacket`
(`PacketCmd_SC.cpp:3643-3733`). This is the same block as the EnterMap kitbag ([KitbagSlot](view.md#kitbagslot)).

- `u8 synType`: `ESynKitbagType` (`CompCommand.h:84-100`). INIT 0, EQUIP 1, UNFIX 2, PICK 3, THROW 4, SWITCH 5,
  TRADE 6, FROM_NPC 7, TO_NPC 8, SYSTEM 9, FORGES 10, FORGEF 11, BANK 12, ATTR 13.
- `i16 capacity` only if the type is INIT.
- Repeated `i16 gridId`, `i16 itemId`. If itemId is not 0: `u32 dbId`; `i16` needLv, num, endure[2], energy[2]; `u8`
  forgeLv, valid, tradable; `i32 expiration`; `u32 boatWorldId` for a ship item; `i32 forge, i32 instId`;
  `u8 hasAttr` and `{i16, i16}` × 5 if it is 1.
- The list ends with `i16 -1`.

`SynBank` can write several such BANK blocks, one for each bank (`Player.cpp:863-869`), but each call names bank 0, so
the body has one block. All four go to self.

**KITBAG** (`SynKitbagNew`, `Character.cpp:5274-5288`; it also sends `CMD_MC_APPEND_LOOK`):

| synType | Sites |
|---|---|
| EQUIP | `CharacterCmd.cpp:908, 2270, 2888, 3176, 3690`; `CharScript.cpp:5640` |
| SYSTEM | `CharacterCmd.cpp:1042`; `Character.cpp:3356, 3430, 3809, 6486-6487`; `CharBoat.cpp:1037`; `CharScript.cpp:6166` |
| UNFIX | `CharacterCmd.cpp:1246` |
| PICK | `CharacterCmd.cpp:1430`; `CharacterSuperCmd.cpp:1240` |
| SWITCH | `CharacterCmd.cpp:1459, 1607`; `CharacterPrl.cpp:1456`; `Character.cpp:7671`; `Expand.h:2374, 2380` |
| THROW | `CharacterCmd.cpp:1569, 1706` |
| BANK | `CharacterCmd.cpp:1849, 1858, 1996, 2005` |
| FORGEF / FORGES | `CharacterCmd.cpp:3283, 3285`; `CharForge.cpp:171, 180, 195`; `CharacterSuperCmd.cpp:910` |
| TRADE | `CharTrade.cpp:2112-2113`; `CharStall.cpp:652, 655, 864, 890` |
| FROM_NPC | `CharacterPrl.cpp:2683`; `Character.cpp:2740, 2904, 3091, 3207, 4043, 4098` |
| TO_NPC | `Expand.h:1704, 1779` |
| ATTR | `Character.cpp:862`; `CharacterRun.cpp:325`; `lua_gamectrl.h:2038` |
| any | Lua `SynChaKitbag` (`Expand.h:5727`) |

**KITBAGTMP** (`SynKitbagTmpNew`, `Character.cpp:5291-5305`): SWITCH at `CharacterCmd.cpp:1465, 1469` and
`Expand.h:2379, 2385`; SYSTEM at `Character.cpp:3504, 3655, 3720` and `CharScript.cpp:6163`.

**BANK** (`CPlayer::SynBank`, `Player.cpp:838-873`; worldId is the controlled character): bank open at
`Player.cpp:929` with INIT; bank operation at `CharacterCmd.cpp:1999, 2008` with BANK. `OpenBank` sets the change flag
of all slots first (`SetBankChangeFlag(0)`), so INIT names each slot, also the empty ones. A BANK sync names only the
changed slots.

**GUILDBANK** has its own section: [GUILDBANK](#guildbank-30).

**Our reader:** `KitbagNotice` (6), `BankNotice` (26), `TemporaryKitbagNotice` (28) and `GuildBankNotice` (30) read the
body as a `KitbagSync`
(`src/OpenPKO.Legacy.Protocol/Messages/Characters/KitbagSync.cs`): the sync type, the capacity only for INIT, and the
[KitbagSlot](view.md#kitbagslot) list. A ship item is found with `KitbagSlot.DefaultBoatItemIds`.

**Our client:**

- **KITBAG:** `ActionNoticeDecoder.Decode` gives `BagChangedEvent(WorldId, BagSync)`. `BagSyncMapper.ToBagSync`
  (`src/OpenPKO.Client.LegacyBridge/Inventory/BagSyncMapper.cs`) keeps the capacity only for INIT (else `null`) and makes
  one `BagSlot(Index, Item)` per slot. An empty slot has a `null` item. An occupied slot keeps item id, need level,
  count, durability and energy (current and maximum), forge level, valid, tradable, dbId (as `IsLocked`: the server
  locks an item by setting it to a value that is not 0, `CharacterPrl.cpp:1451`, and reads nothing else from it),
  expiration, forge (`ForgeParameter`) and instanceId (`InstanceParameter`). Instance attributes 26-47 (the
  `ITEMATTR_VAL_*` ids, `ItemAttrType.h:39-60`) become `CharacterStat` values.
  `BagSync.Type` holds the sync type (`BagSyncType`).
  The subscriber is `WorldScene.ChangeBag`, which calls `CharacterInventory.ChangeBag` (`src/OpenPKO.Client/Inventory/CharacterInventory.cs`). It
  drops a sync with another world id: a ship hold syncs with the ship's world id (`Character.cpp:3091, 3207, 6487`;
  `CharBoat.cpp:1037`). Otherwise it takes the capacity, if present, and replaces the named slots. Then the
  hotbar follows the bag with the sync type ([SHORTCUT](#shortcut-25)).
- **KITBAGTMP:** `TemporaryBagChangedEvent(BagSync)`. The subscriber is `WorldScene.ChangeTemporaryBag`, which calls
  `CharacterInventory.ChangeTemporaryBag`.
- **BANK:** `BankChangedEvent(BagSync)`. The subscriber is `WorldScene.ChangeBank`. `BankSession`
  (`src/OpenPKO.Client/Features/Bank/BankSession.cs`) gives the sync to its `ItemStorage`
  (`src/OpenPKO.Client/Features/Storage/ItemStorage.cs`): INIT replaces all slots and the capacity, each other type
  replaces the named slots. INIT also opens the bank window next to the bag.
- **GUILDBANK:** see [GUILDBANK](#guildbank-30).
- **Sounds:** after a KITBAG sync of the player or of an own ship, and after each KITBAGTMP, BANK and GUILDBANK sync,
  `WorldScene` plays a sound by the sync type, as the original (`NetProtocol.cpp:2321-2375`): PICK and THROW play sound 31, INIT, ATTR and
  EQUIP play none, and every other type plays sound 22 (SWITCH and the `default` branch: UNFIX, TRADE, FROM_NPC,
  TO_NPC, SYSTEM, FORGES, FORGEF, BANK). A KITBAG sync of another character plays none (the original finds no grid
  for it and returns, `:2184`).

Captured on 2026-09-28 from the local stack after an item move (ITEM_POS from slot 0 to slot 6): a KITBAG SWITCH with
slot 0 empty and slot 6 holding item 437. It is pinned in `ServerConnectionTests`.

Captured on 2026-09-29 from the local stack after a [KITBAGTMP_DRAG](#kitbagtmp_drag-29): a KITBAG SWITCH and a
KITBAGTMP SWITCH. Both are pinned in `ServerConnectionTests`.

**Gaps:**

- The sync type is read by the hotbar, the obtained-item system messages for PICK, SYSTEM, TRADE, FORGES and FORGEF
  (`NetProtocol.cpp:2281-2286`) and the bag sounds.
- The bytes of the `BankNotice` test are built after the server writer (`WriteKitbag`). They are not captured.
- The BANK world id is dropped. The server writes the bank for the controlled character only.
- `boatWorldId` is dropped. A ship item is out of scope for the inventory feature.
- Instance attribute ids outside 26-47 are dropped.
- The KITBAGTMP world id is dropped. The server writes the temporary bag for the main character only.
- **The temporary bag has 32 slots on the server** (the captured [TemporaryKitbagSync](items.md#temporarykitbagsync-35--reply-554)
  reply has capacity 32). `CharacterInventory` holds 16, as the spec says, and drops a slot from 16 up with a `Log.Warning`.
  The capacity of the temporary bag is not kept.
- `CMD_MC_APPEND_LOOK`, which `SynKitbagNew` also sends, is not read.
- A later bag capacity change does not come as an INIT sync. It comes as
  [KitbagCapacitySync](items.md#kitbagcapacitysync-551).

### ITEM_FAILED (15)

**Payload:** `i16 failId` (`EItemOperateResult`, `CompCommand.h:255-276`). Server: `Character.cpp:5512-5521`. The
original client shows a system message (`PacketCmd_SC.cpp:1059-1065`).

**To:** self.

**Situations:**

- Any failed item BeginAction: pick, throw, use, unfix, item position, temp-bag drag, delete, bank
  (`CharacterPrl.cpp:2241, 2253, 2263, 2300, 2311, 2322, 2332, 2353`)
- Guild bank operation (`CharacterPrl.cpp:104`)
- NPC buy, sell or give-item failures:
  - KBLOCK: `Character.cpp:2907, 3210, 3336, 3402, 3478, 3629`
  - NONE: `Character.cpp:2912, 3215, 3341, 3407, 3483, 3634`
  - KBFULL: `Character.cpp:3421, 3496, 3647`
  - `enumKBACT_ERROR_FULL` = **-4**, a kitbag code, not an `EItemOperateResult`: `MakeItem` when the bag is full
    (`Character.cpp:3346`, `Libraries/common/include/Kitbag.h:45`). The original client shows "Unknown item usage
    failure code" for it.

**Failure codes** (`EItemOperateResult`). 0 SUCCESS is never sent. The original texts are in `g_GetUseItemFailedInfo`
(`Libraries/common/include/CommFunc.h:461-525`).

| Value | Name | `ItemActionFailure` |
|---|---|---|
| 1 | NONE | `ItemMissing`. Also every `Regroup` error that is not RANGE, for example a move from an empty slot |
| 2 | KBFULL | `BagFull` |
| 3 | UNUSE | `CannotUse` |
| 4 | UNPICKUP | `CannotPickUp` |
| 5 | UNTHROW | `CannotThrow` |
| 6 | UNDEL | `CannotDelete` |
| 7 | KBLOCK | `BagLocked`. The security-code lock, a trade or stall lock of the kitbag, or reading a book |
| 8 | DISTANCE | `TooFar` |
| 9 | EQUIPLV | `LevelTooLow` |
| 10 | EQUIPJOB | `JobMismatched` |
| 11 | STATE | `WrongState` |
| 12 | PROTECT | `Protected` |
| 13 | AREA | `WrongArea` |
| 14 | BODY | `WrongBody` |
| 15 | TYPE | `WrongType` |
| 16 | INVALID | `Invalid` |
| 17 | KBRANGE | `OutOfBagRange` |
| 18 | EXPIRATION | `Expired` |

**Our reader:** `ItemFailedNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/ItemFailedNotice.cs`) reads `Result`.

**Our client:** `ActionNoticeDecoder.Decode` (`ActionNoticeDecoder.cs:29`) gives `ItemActionFailedEvent(Failure)`.
`ItemActionFailureMapper.ToFailure` (`src/OpenPKO.Client.LegacyBridge/Inventory/ItemActionFailureMapper.cs`) casts the code
to `ItemActionFailure` (`src/OpenPKO.Client.Messages/Inventory/Data/ItemActionFailure.cs`), and maps the -4 of `MakeItem` to
`BagFull`. The subscriber is
`WorldScene.ReportItemActionFailure` (`WorldScene.cs:114, 507-510`). It calls `HudScreen.ShowItemActionFailure`
(`HudScreen.cs:140-143`), which shows the text of `ItemActionFailureText.Describe`
(`src/OpenPKO.Client/Inventory/ItemActionFailureText.cs`) in the HUD toast. Each code has its own text. KBLOCK says that
the bag is locked and items can't be moved, in the words of the bag-lock strip.

Captured on 2026-09-28 from the local stack: an ITEM_POS in the locked bag of `Observer` gave
`00000002 00000001 0F 0007` (KBLOCK). It is pinned in `ActionNoticeTests` and `ServerConnectionTests`.

**Gaps:**

- worldId and packetId are dropped. The server sends the notice to self only, so every failure is shown, whatever
  the world id. A failure of a ship's item action shows the same way.
- Any other code outside 1-18 shows "The item action failed. Error N".

### LEAN (16)

**Payload:** `u8 state` (always 0 here), then `i32` pose, angle, x, y, height. Server: `CharacterPrl.cpp:2209-2220`.
Original client: `PacketCmd_SC.cpp:1036-1057`.

**Situation:** relay of the client's BeginAction LEAN (`CharacterPrl.cpp:2187-2232`). **To:** eyeshot, the sender
too. A lean state that is not 0 is sent only in BeginSee (`Character.cpp:558`). This is the only writer of the action
type. The server does not check the anchor, the distance or the pose, and it does not change the character position.
EndAction (`Character.cpp:1683`) does not end the lean, and the server sends no "lean stopped" notice. The pose state
goes back to stand at the next move or skill request (`ResetPosState`, `CharacterPrl.cpp:2027`, `:2103`).

The BeginAction LEAN payload is the same as the notice with no state byte: `i32` pose, angle, x, y, height. The
original client sends it from `CSeatState::_Start` (`STSeat.cpp:26-58`) after the walk to the stand-off point. The
pose is 30 (`POSE_SEAT2`) for a chair box and 31 (`POSE_LEAN`) for a wall mesh. The angle is the helper angle + 90.
x, y and height are the helper position in centimetres (`WorldScene.cpp:1027-1038`).

**Our client:**

- `LeanNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/LeanNotice.cs`) reads the body. It reads the pose fields only
  for state 0, as the original does. For state 0 `ActionNoticeDecoder` makes
  `CharacterPostureChangedEvent(worldId, posture)`, with a `CharacterPosture` in meters (`PostureMapper`). For other
  states it makes no event.
- `WorldScene.ChangePosture` ignores the main character, because the client shows its own posture at the send. Any
  other character in the registry runs onto the anchor and turns to the angle (`Character.TakePosture`,
  `CharacterMotion.WalkOnto`). After the run and the turn, it uses the height in place of the terrain height and loops
  the pose action with a fade, as `CSeatState::FrameMove` (`STSeat.cpp:95-115`) does. A character that is on the
  anchor already does not run.
- A character that comes into view in a posture (BeginSee) shows on the anchor, at the angle and in the pose at once,
  with no run and no fade.
- A move notice (`WorldScene.MoveCharacter`) stands up a remote character in a posture or in Rest. A skill hit
  with the character as the source (`WorldScene.ApplyHit`) does the same.
- The BeginAction LEAN: `PostureEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/PostureEncoder.cs`) takes
  `PostureCommand(worldId, posture)` and writes a `LeanRequest`
  (`src/OpenPKO.Legacy.Protocol/Messages/Play/LeanRequest.cs`). The position and the height go to whole centimetres. The
  packet id comes from the same counter as MOVE.
- `MainCharacterPose` (`src/OpenPKO.Client/Features/Poses/MainCharacterPose.cs`) makes the command:
  - A click on a posture object (`PostureObjectPicker`, `PlacedPostureObject.ToPosture`) walks the main character to
    the stand-off point. This point is at body-radius distance from the anchor, along the angle (`GetAnglePos`,
    `MouseDown.cpp:722`).
  - At arrival within body radius + 1 m of the anchor, the client sends the command. Then the character runs onto the
    anchor and turns to the angle with no move command, and loops the pose after the turn (`STSeat.cpp:66-71`). The
    server position stays at the stand-off point.
  - The next action sends EndAction (`StopMoveCommand`). The character goes back to the terrain height, fades to
    waiting and walks back to the stand-off point with no move command (`PredictedMotion.ReturnTo`), as
    `CSeatState::_End` (`STSeat.cpp:74-93`) does. An action during the run onto the anchor stops the run, and the
    character plays no pose.

**Gaps:**

- The character turns to the angle after the run onto the anchor. The original turns it during the run
  (`FaceTo`, `STSeat.cpp:70`).
- A remote character in a posture stands up at a move notice, or at a skill hit that names it as the source. The
  client does not read the SKILL_SRC notice, so a skill with no hit does not stand it up.
- The original checks that no character stands on the anchor at arrival (`STSeat.cpp:36-48`). Our client checks it
  at the click, with a 5 cm tolerance in place of the exact centimetre.
- The original hides a mount during the pose (`STSeat.cpp:22-25`). The port draws no mounts.
- A notice with a state that is not 0 is dropped. The server sends such a state only in BeginSee. The original
  `NetActorLean` (`NetProtocol.cpp:1179-1190`) ends the current state of the character for it (`ServerEnd`).

### CHANGE_CHA (17)

**Payload:** `u32 mainCharacterId`, the new controlled character. Reader: `ChangeCharacterNotice`
(`src/OpenPKO.Legacy.Protocol/Messages/Play/ChangeCharacterNotice.cs`). Server: `CFightAble::NotiChangeMainCha`
(`FightAble.cpp:1745-1759`). Original client: `PacketCmd_SC.cpp:1113-1119`, then `CBoatMgr::ChangeMainCha`
(`UIBoatForm.cpp:190-213`).

**To:** self. The worldId of the NotiAction is the old controlled character.

**Situations:**

| Situation | Function | worldId | mainCharacterId |
|---|---|---|---|
| Launch | `SkillInBoat` (`FightAble.cpp:1645`), from `BoatEnterMap` | the player's character | the ship |
| Dock | `SkillOutBoat` (`FightAble.cpp:1709`), from `BoatBerth` | the ship | the player's character |

- A login at sea runs `SkillInBoat` before the character is on a map (`CharacterCmd.cpp:60-75`), so no CHANGE_CHA comes.
  The last field of [EnterMap](view.md#entermap-516) names the ship.
- A sunk ship sends no CHANGE_CHA: `BackToCity` calls `SetToMainCha` with no packet (`Character.cpp:1951-1963`), and
  the map entry after it names the player's character.

**Our client:**

- `ActionNoticeDecoder` makes `MainCharacterChangedEvent(worldId, mainCharacterId)`.
- `WorldScene.ChangeMainCharacter` gives the id to `MainCharacterSwitch`
  (`src/OpenPKO.Client/Features/Ships/MainCharacterSwitch.cs`). It also tells whether the character is in the registry and
  in the tree.
- When the character is there, the client binds the movement, the camera, the pickers and the walkability to it. The
  walkability is sea for a ship and land for the player. The client also sets the ship field and cancels the NPC and
  scene event walks.
- A map file has no chunk where the original map has no terrain section, as in open sea. `MapGrid` reads each tile of
  such a chunk as `MapTile.Underwater`: region 0 and no blocked cell, so a ship can sail there. The original also reads
  a section with no block data as its default block, with region 0 and no blocked cell (`ZRBlock::GetBlock`,
  `ZRBlock.cpp:200-220`). A cell outside the map is blocked.
- A launch and a dock close the NPC dialog and all world windows: the inventory, the quest window and the launch list
  (`HudScreen.CloseWindows`). The chat, the game menu and the HUD stay.
- At sea the HUD shows the ship bars over the bottom centre (`ShipFrame`): the ship portrait and level, durability
  (ship HP) to the left, fuel (ship SP) to the right, the ship name and the ship experience. This replaces the sail
  form of the original client. The player frame stays at the top left.
- When the character is not there, the switch keeps the id. The next switch BeginSee of that id completes the change.
- A switch EndSee of the bound character waits until the change. Then the node goes out of the tree.
- The server sends the notice of a launch after the switch BeginSee of the ship and before the switch EndSee of the
  player's character. It sends the notice of a dock after the switch BeginSee of the player's character and before
  the switch EndSee of the ship. `ActionNoticeTests` pins a launch notice and a dock notice that the server sent.

**Gaps:**

- A click on the ship portrait does not open the ship info window. The port has no ship info window.
- The ship experience line shows only when the ship state has level thresholds.

### FACE (19) and SKILL_POSE (21)

**Payload:** `i16 angle, i16 pose`. Server: `CharacterPrl.cpp:2499-2506`, `:2528-2535`. Original client:
`PacketCmd_SC.cpp:1121-1150`.

**To:** eyeshot, the sender too. Both are relays of the client's BeginAction. SKILL_POSE is relayed only when the
character is not a ship, does not move, does not fight, and can move (`CharacterPrl.cpp:2519-2522`). These are the
only writers of the two action types.

**SKILL_POSE situations** (the BeginAction SKILL_POSE handler, `CharacterPrl.cpp:2509-2566`):

| Situation | pose | Server state after the relay |
|---|---|---|
| Rest starts | 16 (`POSE_SEAT`, `g_IsSeatPose`, `CommFunc.h:250-253`) | seat on, skill 202 active script (faster recovery), pose state Seat |
| Rest ends | any other pose. The original client sends 1 (`POSE_WAITING`) | seat off, skill 202 inactive script, pose state Stand |
| A sit while seated, or a stand while not seated | as above | no change. The relay goes out before this check |

The original client sends pose 16 on Insert (`CInsertState::_Start`, `STPose.cpp:61-111`) and the waiting pose on a
second Insert (`CInsertState::Cancel`, `STPose.cpp:113-138`). Its `NetFace` (`NetProtocol.cpp:2093-2140`) ends the
`CInsertState` on the waiting pose, ignores pose 16 for the main character and starts a `CInsertState` for any other
character.

**Our client (SKILL_POSE):**

- `SkillPoseNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/SkillPoseNotice.cs`) reads the body.
  `ActionNoticeDecoder` makes `CharacterRestChangedEvent(worldId, angle, isResting)`. `isResting` is true for pose 16
  only (`RestPoseMapper.IsResting`), as on the server.
- `WorldScene.ChangeRest` ignores the main character, because the client shows its own Rest at the key press. Any
  other character in the registry turns to the angle and fades to action 16, plays it one time and keeps the last
  frame (`Character.Rest`), or fades to waiting (`Character.StandUp`). A sit for a character that is in Rest only
  turns it to the new angle, with no new sit-down motion (`NetFace`, `NetProtocol.cpp:2120-2126`).
- The BeginAction SKILL_POSE: `RestEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/RestEncoder.cs`) takes
  `RestCommand(worldId, angle, isResting)` and writes a `SkillPoseRequest`
  (`src/OpenPKO.Legacy.Protocol/Messages/Play/SkillPoseRequest.cs`): `i16 angle`, `i16 pose`, 16 for a sit and 1 for a
  stand. The packet id comes from the same counter as MOVE.
- `MainCharacterPose` (`src/OpenPKO.Client/Features/Poses/MainCharacterPose.cs`) makes the command:
  - The `rest` input action (default key Insert) calls `ToggleRest`. It sends a sit, or a stand during Rest. It sends
    nothing on a ship, while the main character moves, while it cannot move (`PredictedMotion.CanMove`), or while it
    has a stall open (Set Stall state 99, `WorldScene.ToggleRest`), as the original client does (`IsShop`,
    `STPose.cpp:68-69`, `:115`). On foot, the key first ends the follow of another player and stops its walk. The key
    then does not sit during that walk, because the main character still moves. A cast of the Sit skill (202) ends the
    follow too.
  - A left click in the world during Rest (ground, NPC, scene event, posture object) does not stand the character
    up. `PlayerController` sends it to `TurnInRest`: the character turns to the click point, and the client sends the
    sit again with the new angle (`CMouseDown::MouseButtonDown`, `MouseDown.cpp:156-162`). A click within 500 ms of
    the last sit sends nothing and does not turn the character (`CInsertState::_Start`, `STPose.cpp:79-81`).
  - A held left button during Rest starts the follow-cursor mode, but the character does not move
    (`CMouseDown::CheckWalkContinue`, `MouseDown.cpp:250-251`). The next left press stands the character up and does
    the click (`WorldScene.cpp:385-397`, `ActMove`).
  - A ground click, an NPC click, a scene event click and a posture object click when the main character does not
    rest, and each navigator start (a map click, a quest link), call `StandUp` first. During Rest it sends the stand,
    so the server gets it before the move.
  - The `rest` key during a posture sends EndAction and walks back to the stand-off point. The sit goes out after
    the walk back.
  - The angle is the yaw of the main character.

**FACE:** not read, dropped.

**Gaps:**

- The client does not know the fight state, so the Rest key is not ignored in a fight. In a fight the server ignores
  the sit with no relay (`CharacterPrl.cpp:2521-2522`), but our client shows it.
- A remote stand fades to waiting. The original ends the `CInsertState` (`ServerEnd`).
- In the follow-cursor mode during Rest, the next left press on an NPC, a scene event or a posture object does that
  click after the stand. The original always moves to the point (`ActMove`).
- A remote character that comes into view in Rest shows the last frame of action 16 at once. The original plays the
  sit-down motion.
- Our client keeps 500 ms only between a sit and a click sit. The original also ignores an Insert sit within 500 ms
  of the last sit, and its new `CInsertState` then stays with no sit-down motion and no packet (`STPose.cpp:79-80`).
  The 500 ms check of the stand (`STPose.cpp:119-125`) never stops a stand, because the original sets its time only
  in the stopped case.

### PK_CTRL (22)

**Payload:** `u8 bits`. Bit 0 in PK, bit 1 in gymkhana, bit 2 guild PK. Server: `CharacterPacket.cpp:91-94`. Original
client: `PacketCmd_SC.cpp:3580-3593`.

**To:** eyeshot (`SynPKCtrl`, `Character.cpp:5481-5491`).

**Situations:** enter map (`CharacterCmd.cpp:293`); `CMD_CM_PK_CTRL` (`CharacterPrl.cpp:1890`); BeginAction PK_CTRL
(`CharacterPrl.cpp:2575`); `SetEnterGymkhana` (`Character.cpp:5541`); board a ship (`FightAble.cpp:1662`); leave a ship
(`FightAble.cpp:1722`).

- Enter map: `SubMap::Add` sets the gymkhana bit from `MapCanPK` of the map and the guild bit for map type 3
  (`SubMap.cpp:378-383`). `SubMap::Delete` clears both at map leave (`SubMap.cpp:448-451`). The bits do not change
  inside a map (`AreaChange` has the PK code commented out, `Character.cpp:5523-5530`). EnterMap has no PK byte, so the
  main character gets its bits from this notice, which the server sends right after `AfterPlyEnterMap`.
- Board and leave: the ship has its own bits. The server sends the notice for the ship at board and for the character
  at leave, after the [CHANGE_CHA](#change_cha-17) notice.
- The original client never sends `CMD_CM_PK_CTRL` or BeginAction PK_CTRL (`CS_PKCtrl` is commented out,
  `PacketCmd_CS.cpp:1199-1205`), so bit 0 is on only when the saved character row has it (`GameDB.cpp:321`).
- The same byte is in each [ActorCreate](view.md#actorcreate).

**Our client:**

- `PkControlNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/PkControlNotice.cs`) reads the byte.
  `ActionNoticeDecoder` makes `PlayerKillingChangedEvent(worldId, flags)`. `CharacterStateMapper.ToPlayerKilling`
  gives `PlayerKillingFlags` Own (bit 0), Map (bit 1) and Guild (bit 2).
- `WorldScene.ChangePlayerKilling` writes the game log line `player killing flags of <world id>: <flags>`. It sets
  `CharacterState.PlayerKilling` of the character in the registry (`Character.ChangePlayerKilling`). For the player's
  own character, every nameplate and character takes the new player state (`CharacterRegistry.ChangePlayer`).
- Then it gives the flags of the main character (the player's character on land, the ship at sea) to
  `ZoneWatcher.ChangePlayerKilling`. When the Map flag changes, `MapGrid.IsPlayerKillingOn` changes, and the zone
  banner shows the destination at the main character again. While the Map flag is on, `MapGrid.ZoneRuleAt` and
  `MapGrid.FindAreaRule` give `ZoneRule.PlayerKilling` in place of `Battle`. Safe stays safe.
- On a map that shows no area names, for example `teampk`, `ZoneWatcher` shows the zone banner only for a destination
  with `ZoneRule.PlayerKilling`. This applies to a change of the Map flag and to a new area.
- `CastCheck.CheckTarget` reads the flags of the attacker (the main character) for a harmful skill and the default
  skill, never the flags of the target, in the order of `IsAttack` (`sources/Client/src/IsSkillUse.cpp:194-227`): the
  main character (163), the same team leader (164), the same side above 0 (164, from
  [SideInfo](view.md#sideinfo-542)), then with a flag and no Guild flag the same guild id above 0
  (`skill-check.harmful-on-guild`, a new text: the original sets no message), and with no flag a player or a
  player's ship (166).
- Checked live on 2026-11-12 with two CLI clients (GM2, GM3): on `garner` the notice after the map entry has no flag.
  On `PKmap` it has Map. A player in view sees a player who enters `PKmap` first in a BeginSee with no flag, then in
  this notice with Map. A player who is on `PKmap` already comes in a BeginSee with Map.

**Gaps:**

- Bits 3-7 are dropped. The original client also keeps only bits 0-2 (`NetProtocol.cpp:2735-2741`).
- A notice for a character that is not in view is dropped. The character gets its bits from the next BeginSee.
- The original hides a mount while the character has a PK bit (`sources/Client/src/Character.cpp:62`). The port
  draws no mounts.
- The original shows the name of a player with a PK bit at all times, in red or green
  (`sources/Client/src/UIHeadSay.cpp:397`, `:486-497`). The port does not: Spec: PvP removes this rule.
- On a map that shows no area names, the original shows no zone text (`IsShowSwitch`,
  `sources/Client/src/WorldScene.cpp:287`). The port shows the PK zone banner there: Spec: PvP adds this rule.

### LOOK_ENERGY (23)

**Payload:** 34 × `i16 energy[0]`, 0 for an empty slot. Server: `FightAble.cpp:1241-1256`. Original client:
`PacketCmd_SC.cpp:3571-3578`.

**To:** self, as the main character (`FightAble.cpp:1156-1168`).

**Situation:** only the Lua function `LookEnergy` (`Expand.h:7566-7599`).

**Our client:** not read, dropped.

### TEMP (24)

**Payload:** `i32 itemId, i32 partId`. Server: `CharacterPrl.cpp:2461-2476`.

**Situation:** relay of the client's BeginAction TEMP. **To:** eyeshot.

**Our client:** not read, dropped.

### REQUESTGUILDLOGS (32) and UPDATEGUILDLOGS (33)

The vault log. Each action goes in both directions: the client asks with a [BeginAction](#beginaction-6), and the server
answers with a NotiAction of the same number.

**Payload of the request**

- UPDATEGUILDLOGS (33): none (`CharacterPrl.cpp:2369`).
- REQUESTGUILDLOGS (32): `u16` number of entries that the client has (`CharacterPrl.cpp:2407`).

**Payload of the answer** (`CharacterPrl.cpp:2369-2430`)

- UPDATEGUILDLOGS (33): `u16` number of all entries, then the page with the newest 13 entries.
- REQUESTGUILDLOGS (32): the page after the entries that the client has. It has no number of entries.

A page has up to 13 entries, the newest first:

| Field | Type | Notes |
|---|---|---|
| type | i16 | 0 gold withdrawal, 1 gold deposit, 2 item withdrawal, 3 item deposit |
| time | i64 | Seconds since 1970 |
| value | i64 | The gold, or the item id |
| count | i16 | The asked count of the items, 0 for gold |
| characterId | i16 | The last 16 bits of the character id (`BankLog::userID`, `GameDB.h:340-346`) |

Type 9 with no more fields ends a page with fewer than 13 entries. A page of 13 entries has no end mark. An empty log
has the number 0 and then the end mark.

**Server**

- It sends each answer only for a request, to self. The world id is the character that the request names.
- It reads the log from the database for each request (`CTableGuild::GetGuildLog`, `GameDB.cpp:4415-4444`). It does not
  check the "View vault" permission.
- It sends nothing with no guild (`CharacterPrl.cpp:2371-2373`, `:2402-2404`), and drops the request of a dead character
  (`CharacterPrl.cpp:1966`).
- The log gets an entry for an item move in or out and for a gold action (`CharacterPrl.cpp:80-103`, `:126-173`). A move
  inside the vault gets none. The count is the asked count, also when only a part of the stack fits.
- When the log has 200 entries, the read removes the oldest one, so an answer has 199 entries at most.
- The save skips an entry whose cut character id is 0 (`GameDB.cpp:4451`).

**Original client.** `UIGuildMgr.cpp:695` sends 33 when the log tab opens. `_OnClickNextLogs` (`UIGuildMgr.cpp:398-410`)
sends 32. The readers are `UpdateGuildLogs` (`:288-313`) and `RequestGuildLogs` (`:378-396`). It finds the member with
the signed 16-bit id, so a member with an id above 32,767 shows as "Unknown". It shows the time in GMT -5.

**Our readers:** `GuildBankLogNotice` (33) and `GuildBankLogPageNotice` (32) in `src/OpenPKO.Legacy.Protocol/Messages/Play/`.
Both read the page with `GuildBankLogPage`, which stops at the end mark or after 13 entries.

**Our client**

- `VaultLogEncoder` (`src/OpenPKO.Client.LegacyBridge/Guild/VaultLogEncoder.cs`) takes `RequestVaultLogCommand(worldId)` for
  33 and `RequestVaultLogPageCommand(worldId, entryCount)` for 32. The world id is the character of the player, not the
  ship.
- `ActionNoticeDecoder` gives `VaultLogReceivedEvent(EntryCount, Entries)` for 33 and `VaultLogPageReceivedEvent(Entries)`
  for 32. The subscriber is `WorldScene`, which gives both to `VaultLog` (`src/OpenPKO.Client/Features/Guild/VaultLog.cs`).
- `GuildWindow` shows the Logs tab only with the "View vault" permission. Each opening of the tab removes the entries and
  sends 33. Next sends 32 only when the client does not have that page, and one time for each page. Previous sends nothing.
- The number of pages comes from 33. A page that ends early is the last page, so the number goes down when the server has
  fewer entries than it said. An empty page keeps the page on the screen.
- `VaultLog` ignores a 32 that it does not wait for, for example the answer from before the tab opened again, and each
  answer after the log was removed. The log goes away with the vault contents: when the player leaves the guild and at a
  lost connection.
- The member is the guild member whose id has the same last 16 bits, or "Former member". When two members match, the row
  has both names. The time is in the time zone of the computer.

**Gaps:**

- The bytes of the `GuildBankLogTests` are built after the server writer. They are not captured, and no request was run
  live.
- The world id is dropped. The server writes the log for the character that the request names only.
- When the vault changes between two pages, each new entry moves the older entries by one place, so an entry can show again
  on the next page. The log loads again when the tab opens.
- A player that opens the tab or asks for a page while dead gets no answer. The tab stays empty, or Next stays disabled,
  until the tab opens again.
- A server where `time_t` has 32 bits, such as our Linux image up to `sha-e3f0014`, saves a wrong log, because
  `CTableGuild::SetGuildLog` (`GameDB.cpp:4457`) printed `time_t` with `%lld`. The entry reads back with the time
  2038-01-19 03:14:07 UTC and the character id 0. The next save skips an entry with the id 0, so only the newest entry
  stays. The original server on Windows has a 64-bit `time_t` and is correct. The client shows what it gets.
- A former member shows with the name of a present member when their ids are a multiple of 65,536 apart.
- An entry of an unknown type shows as a gold withdrawal. The server writes no such type.

---

## BeginAction (6)

`CMD_CM_BASE + 6`. Client to server.

**Payload:** `u32 worldId, u32 packetId, u8 actionType`, then the body. Original client: `ProCirculateCS.cpp:23-384`.
The MOVE body is one sequence: `u16` byte length, then `{i32 x, i32 y}` × n in centimetres (`:52-57`).

**Our client**

- It sends **MOVE (1)**, **SKILL (2)**, **ITEM_PICK (8)**, **ITEM_THROW (9)**, **ITEM_UNFIX (10)**, **ITEM_USE (11)**,
  **ITEM_POS (12)**, **ITEM_DELETE (13)**, **LEAN (16)**, **EVENT (18)**, **STOP_STATE (20)**, **SKILL_POSE (21)**,
  **SHORTCUT (25)** and **KITBAGTMP_DRAG (29)**. `BeginActionRequest` (`Messages/Play/BeginActionRequest.cs`)
  writes the header, and each action type has its own subclass that writes the body: `MoveRequest`
  (`Messages/Play/MoveRequest.cs`) writes the path, `ItemPickRequest` (`Messages/Play/ItemPickRequest.cs`) the pick
  up ([ITEM_PICK](#item_pick-8)), `ItemThrowRequest` (`Messages/Play/ItemThrowRequest.cs`) the
  throw, `ItemUnfixRequest` (`Messages/Play/ItemUnfixRequest.cs`) the unequip, `ItemUseRequest`
  (`Messages/Play/ItemUseRequest.cs`) the equip, `ItemMoveRequest` (`Messages/Play/ItemMoveRequest.cs`) the item move,
  `ItemDeleteRequest` (`Messages/Play/ItemDeleteRequest.cs`) the delete, `TemporaryKitbagDragRequest`
  (`Messages/Play/TemporaryKitbagDragRequest.cs`) the take from the temporary bag, `EventRequest`
  (`Messages/Play/EventRequest.cs`) the scene event trigger, `LeanRequest` (`Messages/Play/LeanRequest.cs`) the
  posture ([LEAN](#lean-16)), `SkillPoseRequest` (`Messages/Play/SkillPoseRequest.cs`) the Rest
  ([SKILL_POSE](#face-19-and-skill_pose-21)), `StopStateRequest` (`Messages/Play/StopStateRequest.cs`) the state
  removal ([STOP_STATE](#stop_state-20)), `ShortcutRequest` (`Messages/Play/ShortcutRequest.cs`) the shortcut
  slot ([SHORTCUT](#shortcut-25)). [ITEM_THROW](#item_throw-9),
  [ITEM_UNFIX](#item_unfix-10), [ITEM_USE](#item_use-11), [ITEM_POS](#item_pos-12), [ITEM_DELETE](#item_delete-13),
  [EVENT](#event-18), [KITBAGTMP_DRAG](#kitbagtmp_drag-29) and [SKILL](#skill-2) (`SkillRequest`) have their own
  sections. The rest of this section is about MOVE.
- `MoveEncoder` (`MoveEncoder.cs:11-21`) takes `MoveCommand(worldId, path of 2 or more points)`. packetId is
  `++_packetId` (`ServerConnection.cs:176-179`), reset to 0 on connect (`:64`). Registered at
  `ServerConnection.Messages.cs:31-32`.
- The only sender is `PredictedMotion.SendMove` (`PredictedMotion.cs:247-283`, send at `:260`). The path goes from the
  last known server position to the target. It is called from:
  - `StartMove`, when no move waits for a server end (`:222-227`)
  - `AcceptServerEnd`, for the pending move after the server ends the current one (`:290-293`)
  - `AbandonMove`, then `StartMove`, when a move was pending (`:316-318`)
- `StartMove` comes from `MoveTo` (a click, `PlayerController.cs:128`) and `RunToward` (a held button follows the
  cursor, `PlayerController.cs:174`). The follow of another player (`FollowController`, started by Alt + left click in
  the world or on a party frame, or by the player menu) calls it through `MoveOnCompletePathInWindow`, at most each
  0.5 s. It has no packet of its own.

**Server reaction.** Dispatch at `CharacterPrl.cpp:297-310`. Handler `CCharacter::BeginAction` (`:1960-2581`).

- It applies the packet to the controlled character or to the main character whose id equals worldId. Any other id is
  ignored with no reply (`:304-307`).
- **Dropped with no reply:**
  - the character is not alive (`:1966-1973`)
  - the controlled character has no map (`:1974-1981`, `:1997-2004`)
  - `Cmd_BeginMove` finds the character not alive (`CharacterCmd.cpp:326-328`)
  - a move while already moving to the same end point (`CharacterCmd.cpp:347-353`)
- **FailedAction** with type 1:
  - EXISTACT: an action still runs (`CharacterPrl.cpp:2006-2015`), or the character sits (`:2017-2026`)
  - MOVEPATH: no path data (`:2033-2042`), or more than `defMOVE_INFLEXION_NUM` points (`:2043-2052`)
  - ACTFORBID: move is forbidden (`CharacterCmd.cpp:329-336`), the character is about to sleep (`:338-345`), or MSPD
    is 0 (`:355-362`)
  - MOVEPATH: a point is not a valid map position (`:364-372`)
- **Success:** `Cmd_BeginMove(ping, path, n)` (`CharacterPrl.cpp:2055`) adds the move to `m_CAction` and runs
  `DoNext` (`CharacterCmd.cpp:388-392`). `DesireMoveBegin` starts it at once or keeps it until the previous pre-move
  time ends (`MoveAble.cpp:389-415`). The MOVE NotiActions follow, as the MOVE table shows.
- **No reply:** our client waits `AnswerTimeout` = 3 s, then `AbandonMove` snaps it to the server position
  (`PredictedMotion.cs:139-144`).

### SKILL (2)

**Type:** C→S game, BeginAction 6, action 2. Writer: `SkillRequest` (`Messages/Play/SkillRequest.cs`).

**Payload.** Original client: `ProCirculateCS.cpp:99-110`, filled in `CAttackState` (`STAttack.cpp:594-636`).

| Field | Type | Notes |
|---|---|---|
| chMove | u8 | 2: walk the path, then cast. The server takes no other value |
| fightId | u8 | The server reads it and does not use it (`CharacterPrl.cpp:2108`). We send 0 |
| path | sequence | Only if chMove is 2. As MOVE: `u16` byte length, then `{i32 x, i32 y}` × n in centimetres. At most `defMOVE_INFLEXION_NUM` (32) points |
| skillId | i32 | |
| tarInfo1 | i32 | Target world id, or x of a ground point for an area skill |
| tarInfo2 | i32 | Target handle, or y of a ground point |

When the target is already in range, the original client sends a path of 2 points: its server position and the
target position (`STAttack.cpp:614-621`).

**Server reaction.** `CharacterPrl.cpp:2058-2165`, then `Cmd_BeginSkill` (`CharacterCmd.cpp:426-621`).

- **FailedAction** with type 2:
  - ACTFORBID: the kitbag is locked (`CharacterPrl.cpp:2064`), a bank is open (`:2080`), or the skill is not active or
    the character cannot use skills now (`CharacterCmd.cpp:518`)
  - EXISTACT: an action still runs (`CharacterPrl.cpp:2086`), or the character sits (`:2096`)
  - MOVEPATH: no path data (`:2116`), or more than 32 points (`:2126`)
  - NOSKILL: no skill with that id (`:2146`), the character does not have it (`CharacterCmd.cpp:496`), or its level data
    is missing (`:507`)
  - SKILL_NOTMATCH: the skill does not fit the character, for example a land skill on a ship (`CharacterCmd.cpp:450`)
  - NOOBJECT: no entity with that world id and handle (`CharacterCmd.cpp:543`)
- **FailedAction** with type **1** (MOVE): the character is about to sleep (`CharacterCmd.cpp:434`), cannot move and
  the path has two different points (`:442`), or a path point is not a valid map position (`:528`).
- **Dropped with no reply:** chMove is not 2 (a system notice only, `CharacterPrl.cpp:2157-2164`), the character is
  not alive (`CharacterCmd.cpp:429`), or the same skill on a target in range while the fight runs (`:550-558`,
  `:565-573`).
- **Success:** the move and the skill go into `m_CAction` (`CharacterCmd.cpp:604-620`). A running action ends first
  (`m_CAction.End()`, `:607`). The server walks the path. When the target is in range, it sends a MOVE with INRANGE.
  Then it sends SKILL_SRC for each cast. The default skill repeats until a stop state.

**Our client:**

- `CastSkillEncoder` (`Play/CastSkillEncoder.cs`) takes `CastSkillCommand(worldId, path of 2 to 32 points, skillId,
  targetId, targetHandle)` and writes chMove 2 and fight id 0. The path goes to whole centimetres as for MOVE. Packet
  ids as for MOVE.
- It also takes `CastSkillOnGroundCommand(worldId, path of 2 to 32 points, skillId, groundPoint)`. The ground point is
  in metres. The encoder writes it in whole centimetres as tarInfo1 (x) and tarInfo2 (y), with
  `SkillRequest.TargetPoint`.
- The sender picks the command for each cast kind (from the skills spec):

  | Cast kind | Condition | Command | Path end |
  |---|---|---|---|
  | Skill on a character | no `target.area`, or `target.area.kind` splash; distance > 0 | `CastSkillCommand` with the target world id and handle | target server position |
  | Area skill on the ground | kind area, distance > 0 | `CastSkillOnGroundCommand` with the ground point | the ground point |
  | Self cast | target type self, distance 0 | `CastSkillCommand` with the caster world id and handle | none: 2 equal points, the caster server position |
  | Range 0 area cast | kind area, distance 0 | `CastSkillOnGroundCommand` with the caster server position | none: 2 equal points |
- The game client sends it on a left click on a live monster (`PlayerController`, then `PlayerAttack.Start`, then
  `PredictedMotion.MoveToAttack`). The path is `Pathfinder.FindPath` from the server position of the player to the
  server position of the target (the last point of its followed path). With less than 2 points, the path is these 2
  positions. The skill is the default skill. The local walk follows the path in 1.5 m steps and stops at the first
  step in range (`AttackRange.CutPath`), as the server does (`MoveAble.cpp:683-778`): each path corner starts a new
  step, and the range is checked after each step. The character swings when its local walk ends.
- `PlayerAttack` sends a new attack after a MOVE ARRIVE or BLOCK, a SKILL_SRC TARGET_OUT, STOP or NO_EXPEND, and a
  FailedAction. The new attack waits 0.3 s after the last send. After 3 new sends with no SKILL_SRC ON between them,
  the attack stops. Both are `[Export]` values of `PlayerAttack`. When a move or an attack still waits
  for its server end, it sends EndAction first and sends the attack after the server end. The click also stops the
  navigator and the NPC and scene event walk requests (`WorldScene.ClickTarget`). While the attack waits for its
  server end, `PredictedMotion.IsMoving` stays true, so the rest key and a scene event trigger wait for it.
- The game client also sends a skill that is not the default skill (`PlayerAttack.UseSkill`, then
  `PlayerAttack.Cast`). A double click on a skill window row arms the skill (`PlayerAttack.ArmedSkill`). The next left
  click on a valid target sends a skill on a character on the same path as the attack. A self cast and a range 0 cast
  go out at once: `CastSkillCommand` with the caster ids, or `CastSkillOnGroundCommand` at the caster server position
  for kind area (`PredictedMotion.CastAtServerPosition`), both with 2 equal points. `PlayerAttack` does not send a
  cast again. The cast ends after its swing when the server ends it (SKILL_SRC with a state that is not 0), and at
  once on a FailedAction or a MOVE end with no INRANGE. After a cast on the attacked monster, the attack goes on with
  the default skill.
- A left click on the ground with an area skill armed (kind area, distance above 0) sends `CastSkillOnGroundCommand`
  at the ground point under the pointer, on the same path as the attack (`PlayerAttack.Cast` with the ground point,
  then `PredictedMotion.MoveToAttack` with the point). The attack range is the caster radius plus the skill distance, and
  for a skill on a character also the target radius (`AttackRange.Measure`). The local walk stops at the first
  step in attack range, and the character turns to the point and swings when its walk ends. A left click on the ground with
  a skill armed for a character walks there, and the skill stays armed.
- Shift + left click with a skill that does not loop and has a distance above 0 starts the skill repeat
  (`SkillRepeat`, `PlayerAttack.RepeatCast`). After each cast ends, the client sends the same skill on the same target
  or ground point again. Each send waits for the ready time of the last cast (the skill bag cooldown, or the attack
  time for a skill with no `cast.cooldown`, counted from the send and again from the MOVE INRANGE), for the end of the
  cooldown clock of the skill, and for 0.5 s after the last turn (`PlayerAttack.RepeatInterval`, an `[Export]`
  value). The clock starts again at each repeat swing. At its turn, the repeat stops when the target is
  not in the world, the target rules of the skill fail, or the ground point is out of attack range with no path to it. Any
  other left click stops it.
- `OpenPKO.Client.Cli` sends it in the `attack` step: the path is the own position and the target position, the skill is
  the default skill. The `cast` step sends one of the four cast kinds with any skill id (`docs/agents/client-cli.md`).

**Confirmed live on 2026-10-28 in the game client** (`GM1`, launch profile `gm1`, a Melon 96 and a Navy Token Box 1013
made with `&summon` by `GM2`): a click on each sent skill 38. The swing repeated with poses 7, 8 and 9 at random, and
each fight ended with TARGET_DIE. A ground click in a fight ended it with CANCEL, then the walk went out. A click on a
second monster in a fight ended the first fight with CANCEL, then the attack on the second monster went out and
killed it.

**Confirmed live on 2026-10-28:** `GM1` in `OpenPKO.Client.Cli` sent skill 38 at a Melon 96 and a Bandit 93. The server
walked the character into range (MOVE with INRANGE), sent SKILL_SRC and the hits, and killed both. The request bytes are
pinned in `BeginActionRequestTests`.

**Confirmed live on 2026-11-02:** `GM2` in `OpenPKO.Client.Cli` (`cast` step, skills taught with `&skill <id>,1,0`, SP set
with `&attr 2,1000`) got MOVE INRANGE and SKILL_SRC STOP for each cast kind: self cast Will of Steel 63 (target the
caster, skill state 70 on the caster), Break Armor 222 on a summoned Melon 96 (a hit on the Melon), ground cast True
Sight 116 at a point 3 m away and range 0 area cast Tiger Roar 127 at the caster position. For the two point casts,
SKILL_SRC has no target id and the target position is the sent point. With too little SP, skills 222, 116 and 127 got SKILL_SRC
STOP and NO_EXPEND.

**Confirmed live on 2026-11-02:** `GM2` in `OpenPKO.Client.Cli` cast Break Armor 222 on a Melon 96 17 m away. The server
walked the character 9 m along the path, sent MOVE INRANGE at about 8 m from the Melon, then SKILL_SRC STOP. A cast of
True Sight 116 on a ground point 12 m away walked 6.4 m and got MOVE INRANGE at 5.54 m from the point (the step before
ended at 6.73 m), then SKILL_SRC STOP with the point as the target position: the attack range on a ground point has no target
radius.

**Gaps:**

- A cast on a ground point shows the swing of the caster, but no skill effect and no impact at the point: the effects
  need a target character (`CharacterAttack.FollowPose`).

### ITEM_THROW (9)

**Payload:** `i16 grid, i16 count, i32 x, i32 y` (`CharacterPrl.cpp:2244-2255`). x and y are the drop position in
centimetres. Original client: `ProCirculateCS.cpp:170-182`; `stNetItemThrow` keeps the count as a `long` and writes
it as `i16`.

**Original client.** A drag of a bag item out of the window (`CEquipMgr::evtThrowItemEvent`,
`UIEquipForm.cpp:1493-1549`) takes the mouse point on the map. `_GetThrowPos` (`:1479-1491`) moves it to 1 m from the
character in the direction of the mouse, or to the character's own position when that point cannot be walked on. A
stack of more than one opens a number box filled with the whole stack (`:1538-1546`). A Yes/No box follows only when
the "throw item hint" option is on (`_SendThrowData`, `:1577-1619`). A ship deed (type 43) asks first with a box of its
own. `ThrowSelectedItems` (`:51-92`) throws each selected item with its whole stack.

**Our client**

- `ThrowBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/ThrowBagItemEncoder.cs`) takes
  `ThrowBagItemCommand(worldId, bagSlot, count, dropPosition)` and writes an `ItemThrowRequest`. The drop position is
  in metres; `MapPointMapper.ToPacketPoint` writes it in whole centimetres. The packet id comes from the same counter
  as MOVE. Registered at `ServerConnection.Messages.cs:53-54`.
- `CharacterInventory.ThrowBagItem(source, count, dropPosition, items)` (`CharacterInventory.cs:143-153`) gives the
  command when `CanThrowBagItem` is true and the count is 1 to the stack. `CanThrowBagItem` needs a bag that is not
  locked (also while an unlock waits, and during a sort), an item inside the capacity, an item in the item table, and
  no Throw restriction (`ItemTooltipMapper.RestrictionsOf`, `ItemTooltipMapper.cs:221-241`): the item table allows a throw,
  the item is tradable and it has no item lock (a database id). The tooltip's "Can't throw" chip uses the same rule.
  Else it gives `null` and nothing is sent. The bag does not change until the KITBAG THROW sync.
- The drop position is the player's own map position (`WorldScene.ThrowBagItem`, `WorldScene.cs:590-603`), not a
  point under the mouse.
- The senders are in `InventoryWindow`:
  - A drag of a bag item that ends outside every control, with no drop taken (`ThrowItemDraggedOut`,
    `InventoryWindow.cs:715-723`). A drop on the window itself or on another HUD control throws nothing.
  - Throw in the right-click menu of a bag item (`ClickBagItem`, `:635-648`). The entry is disabled when
    `CanThrowBagItem` is false.
  - Both open `ConfirmThrow` (`:725-746`): a single item asks "Throw <name> away?" in `ConfirmPopup` (Throw in a red
    pill, Cancel); a stack opens `QuantityPopup` "Throw how many <name>? 1 to N.", filled with the whole stack, with a
    red Throw pill. The confirm emits `BagItemThrowRequested`; `HudScreen` passes it on to `WorldScene.ThrowBagItem`.

**Server reaction.** `Cmd_ThrowItem` (`CharacterCmd.cpp:1476-1586`):

- ITEM_FAILED KBLOCK when the bag is locked with the security code, the character reads a book, or the kitbag is
  locked by a trade or stall (`:1478-1490`); STATE when item actions are not allowed (`:1487-1488`).
- ITEM_FAILED DISTANCE when the drop position is more than `defTHROW_DISTANCE` = 350 cm from the character
  (`:1494-1495`, `CompCommand.h:455`).
- ITEM_FAILED NONE for an empty slot or an unknown item (`:1500`).
- ITEM_FAILED UNTHROW when the server item table does not allow a throw, the item is not tradable, or it has a
  database id (`:1511-1517`); on a ship, also for an item that goes to the kitbag.
- A ship deed (type 43) takes its ship off the character (`BoatClear`, `:1521-1535`).
- ITEM_FAILED AREA when the drop position and the character are not both on land or both at sea (`:1543-1544`).
- A count of 0 throws the whole stack; a count above the stack is cut to the stack (`:1546-1552`).
- Success: KITBAG NotiAction with sync type THROW to self (`:1569`), then the item appears on the ground at the drop
  position (`ItemSpawn`, `:1581`, `CMD_MC_ITEMBEGINSEE` 506 to the eyeshot).

**Checked** on 2026-09-29 against the local stack, as `Observer`, in a windowed run of the client: the right-click
menu threw a Hunter Vest after the confirmation; a drag of 20 Apples out of the window opened the quantity popup, and
5 went to the ground (15 stayed). A console tool captured, pinned in `ServerConnectionTests`:

- A throw of bag slot 13 at the character's position: `00000002 00000001 06 04 000D 0000 FFFF` (KITBAG THROW, slot 13
  empty), then 506.
- A throw at a position 17.5 m away: `00000002 00000001 0F 0008` (ITEM_FAILED DISTANCE).

**Gaps:**

- The drop position is the character's own position. The original drops 1 m toward the mouse. The thrown item shows
  on the ground ([ItemBeginSee](view.md#itembeginsee-506)), and [ITEM_PICK](#item_pick-8) picks it up again.
- The client position is the predicted one. A throw sent while the character walks can be more than 3.5 m from the
  server position and gets DISTANCE. The first windowed run met this.
- A refused throw is shown in the HUD toast. A drag of an item that `CanThrowBagItem` refuses shows nothing.
- Ship deeds (type 43) have no throw and delete flags in our item table, because ship types are out of the content
  scope. The client disables both entries for them. The server allows both for the deed in its `ItemInfo.txt`; a
  throw of `Observer`'s Vessel Deed was accepted, and picking it up again reset the ship to level 1 with 0
  experience (system messages 517 "After trade, ship level becomes 1").
- An equipped item cannot be thrown. ITEM_UNFIX with grid -2 is not sent.
- AREA is not checked by the client: the drop position is the character's own, which is always the same area.

### ITEM_PICK (8)

**Payload:** `u32 itemWorldId, i32 itemHandle` (`CharacterPrl.cpp:2234-2243`). Original client:
`ProCirculateCS.cpp:159-169`. worldId in the header is the main character: the ship while the player sails.

**Original client.** All sends check `IsPick` of the item record and use `defPICKUP_DISTANCE` = 700 cm
(`Libraries/common/include/CompCommand.h:454`).

- Hover: `HitSceneItemText` (`Scene.cpp:725-745`) tests the ground items before the characters
  (`WorldScene.cpp:945-967`). An item that can be picked up shows `stPick`. Any other item shows the default cursor,
  and a click on it is a ground click.
- Click: `CMouseDown::ActPickItem` (`MouseDown.cpp:599-635`) walks onto the item and adds `CPickState`.
  `CPickState::_Start` (`STNpcTalk.cpp:91-103`) sends when the walk ends within 700 cm of the item.
- Ctrl+A: `CMouseDown::PickItem` (`MouseDown.cpp:129-140`) calls `CWorldScene::PickItem` (`WorldScene.cpp:1966-1996`).
  It sends one ITEM_PICK for each shown item that can be picked up within 700 cm of the server position, or 800 cm
  while the character moves. It shows "Obtain [n] item(s)" (string 195) when it sends one or more.
- Ctrl+Shift+A also turns auto pick on or off, with the system message "Item Auto-Grab: On" or "Off" (strings 792,
  793, `WorldScene.cpp:1274-1282`). While it is on, `CWorldScene::_FrameMove` runs `PickItem` every 10 s
  (`WorldScene.cpp:540-547`), with no message.

**Our client**

- `PickUpItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/PickUpItemEncoder.cs`) takes
  `PickUpItemCommand(worldId, itemWorldId, itemHandle)` and writes an `ItemPickRequest`. The packet id comes from the
  same counter as MOVE. Registered in `ServerConnection.Messages.cs`.
- The only sender is `WorldScene.PickUpGroundItem`. It answers the `PickUpRequested` signal of
  `GroundItemCollector` (`src/OpenPKO.Client/Features/GroundItems/GroundItemCollector.cs`), with the world id of the main
  character: the ship while the player sails, so the item goes into the cargo.
- Hover: `PlayerController.ShowWorldHover` tests the ground items after the scene events and before the characters.
  `GroundItemSpawner.Pick` uses `BoundsPicker` with the box of the model bounds, at least 0.5 m on each axis. An item
  that waits for its source is hidden and is not found. An item that can be picked up shows `pick`. Any other item
  shows `normal`, and a click on it is a ground click, as in the original.
- Click: `PlayerController` emits `GroundItemClicked`. `WorldScene.ClickGroundItem` cancels the other walk requests
  and calls `GroundItemCollector.Collect`. A character that stands within 7 m gets the pick at once. Else the
  collector asks for a walk onto the item (`WalkRequested`, `PredictedMotion.MoveTo`), and sends one pick when the
  walk ends (`PredictedMotion.IsMoving` is false) within 7 m. When the item goes from the ground before that, nothing
  is sent. A click on the ground, a character, an NPC, a scene event, a posture object or the map cancels the pick.
- Ctrl+A (input action `pick_up_all`): `GroundItemCollector.CollectAll` sends one pick for each item of
  `GroundItemSpawner.FindPickable` within 7 m of the predicted position, or 8 m while the character moves. It skips
  items that wait for their source and items that cannot be picked up. It shows no count message.
- Ctrl+Shift+A (input action `auto_pick`) runs pick-all, then turns auto pick on or off with the toast "Auto pick is
  on" or "Auto pick is off". While it is on, the `AutoPickTimer` (10 s) of the collector runs pick-all.
- `OpenPKO.Client.Cli` sends it with the steps `pick-up <item name>` and `pick-up-all`.

**Server reaction.** `Cmd_PickupItem` (`CharacterCmd.cpp:1260-1434`). Each failure is ITEM_FAILED
([ITEM_FAILED (15)](#item_failed-15)), shown in the HUD toast:

- STATE when item actions are not allowed (`:1262-1263`).
- NONE when the item is not a live entity, not an item, or not in the item table (`:1265-1273`), and for a kitbag
  error that is not a full bag (`:1360`).
- UNPICKUP when the item record does not allow a pick up (`:1275-1276`).
- KBLOCK when the map is missing (`:1281-1282`), the kitbag is locked, the bag has the security-code lock, or the
  character reads a book (`:1300-1308`).
- AREA when the item is on land and the character is at sea (`:1283-1285`). DISTANCE when the item is at sea and the
  character is not on a ship (`:1291-1292`).
- On a ship, the item goes into the cargo of the ship, or into the bag of the player when the record says so
  (`chPickTo`, `:1289-1297`).
- PROTECT when the item belongs to another player and that player is in no party, or in another party
  (`:1310-1325`).
- UNUSE, with a system notice, when a ship deed comes to a player who has the most ships (`:1328-1336`).
- DISTANCE when the item is more than 700 cm from the server position of the character (`:1340-1341`).
- KBFULL when nothing fits in the bag (`:1347-1356`). When only part of a stack fits, the rest stays on the ground.
- Success: a system message to the party (`:1407-1425`), the item leaves the map ([ItemEndSee](view.md#itemendsee-507)
  to the eyeshot) when all of it was taken, and a KITBAG NotiAction with sync type PICK to the character that holds
  the bag (`SynKitbagNew(enumSYN_KITBAG_PICK)`, `:1430`): the player, or the ship for the cargo.

**Checked** on 2026-11-17 on the test server, in garner near (2233, 2601), with `GM1` in the editor and `GM2` in
`OpenPKO.Client.Cli`. `&make <id>,1,0,0` of `GM2` put the items on the ground:

- CLI: `pick-up Apple` from 1.5 m, and from 12 m with a walk first, and `pick-up-all` with two items. Each pick gave
  ItemEndSee, then KITBAG with sync type PICK.
- Client: a click on an Apple 12.8 m away walked `GM1` to it and picked it up. Ctrl+A picked up two Short Swords in
  range (bag 33 to 35). Ctrl+Shift+A showed "Auto pick is on", and a Short Sword made near `GM1` went into the bag
  within 5 s. A click on the loot of a Sleepy Snail that `GM2` killed walked `GM1` to it and showed "This item is
  protected".

**Gaps:**

- The original measures pick-all from the server position. We measure from the predicted position, so a pick-all
  while the character walks can get DISTANCE.
- The original blocks a second click on the same item for `DELAY_TIME` (`MouseDown.cpp:613-622`). We have no delay.
- The original shows a pick sign at the item after a click (`MouseDown.cpp:628-630`). We show only the click ring.
- No live check yet of the pick from a ship into the cargo.

### ITEM_UNFIX (10)

**Payload:** `i8 linkId, i16 grid`, then `i32 x, i32 y` only when grid is -2 (`CharacterPrl.cpp:2266-2302`). The
original client writes x and y for every negative grid (`ProCirculateCS.cpp:195-209`); the server reads them only for
-2, so a -1 packet from the original client has 8 bytes the server does not read.

| grid | Meaning |
|---|---|
| 0 or more | into this bag slot |
| -1 | into the first free bag slot |
| -2 | onto the ground at x, y (centimetres) |

**Original client.** A drop of an equip slot onto any bag slot, empty or filled, sends that slot
(`UIGlobalVar.cpp:211-230`, `UIEquipForm.cpp:1733-1743`). A double-click on an equip slot sends -1
(`UIItemCommand.cpp:2081-2085`). A drop outside the window sends -2 with a position (`UIEquipForm.cpp:1303`).

**Our client**

- `UnequipItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/UnequipItemEncoder.cs`) takes
  `UnequipItemCommand(worldId, slot, bagSlot)` and writes an `ItemUnfixRequest` with the `EquipmentSlot` value as the
  link. The packet id comes from the same counter as MOVE. Registered at `ServerConnection.Messages.cs:49-50`.
- `ItemUnfixRequest` reads and writes all three grid variants. The client sends only a bag slot of 0 or more.
- `CharacterInventory.UnequipItem(slot, destination)` (`CharacterInventory.cs:140-143`) gives the command when the bag
  is not locked (also while an unlock waits), the equip slot holds an item, and the destination is an **empty** bag
  slot inside the capacity. Else it gives `null` and nothing is sent. The inventory does not change until the LOOK and
  KITBAG syncs.
- The sender is `InventoryWindow`. A drag starts on an equip cell where `CanUnequipItemFrom` is true
  (`InventoryWindow.cs:468-480`). A drop on a bag cell where `CanUnequipItem` is true emits `ItemUnequipRequested`
  (`:543-550`). `HudScreen` passes it on to `WorldScene.UnequipItem` (`WorldScene.cs:531-537`).

**Server reaction.** `Cmd_UnfixItem` (`CharacterCmd.cpp:1065-1253`):

- ITEM_FAILED KBFULL when the bag has no free slot (`:1076-1080`), before any other check. A screen notice (860) "Please
  Make Sure You Have 5 slots Empty !" comes with it, though the check is for 0 free slots.
- ITEM_FAILED STATE when item actions are not allowed; KBLOCK when the kitbag is locked (trade or stall), locked with
  the security code, or the character reads a book.
- ITEM_FAILED NONE for a link outside 0-33. An empty link is a success with no sync.
- A link that holds 9999 (the other hand of a two-handed item) unfixes the other hand; 9998 unfixes the body.
- `CKitbag::Push` (`Libraries/common/src/Kitbag.cpp:622-790`) puts the item in the grid slot when it is empty, or
  onto a stack of the same item. **A filled grid slot does not swap:** the item goes to the first free slot.
- -2: ITEM_FAILED UNTHROW when the item cannot be thrown or is not tradable; the item appears on the ground.
- Success: LOOK NotiAction SWITCH to the eyeshot (`SynLook`, `:1230-1233`), KITBAG NotiAction with sync type UNFIX to
  self (`:1245-1246`), and the attributes.

**Gaps:**

- The client refuses a drop onto a filled bag slot. The original sends it, and the server puts the item in the first
  free slot, not in the slot under the cursor.
- A double-click on an equip slot does nothing. The original unequips it into the first free slot.
- Unfix to the ground (-2) is not sent. A drag of an equip slot out of the window does nothing; only bag items are
  thrown ([ITEM_THROW](#item_throw-9)).

### ITEM_USE (11)

**Payload:** `i16 grid, i16 targetGrid` (`CharacterPrl.cpp:2256-2264`). Original client: `ProCirculateCS.cpp:183-193`.

For an equipment item, targetGrid is not a link:

| targetGrid | Meaning (`Cmd_UseItem`, `CharacterCmd.cpp:725-726`) |
|---|---|
| -2 | the second link: a type 1 item (sword) goes to link 6, a type 26 item (ring) to link 8, when the item fits there |
| anything else | the first free link the item fits, or the first link it fits when all are full |

For a consumable, targetGrid is the bag slot of the target item (pet food, `UIItemCommand.cpp:1860-1896`), or -1
for no target item (`ItemUseRequest.NoTargetItem`).

**Original client.** `stNetUseItem` sets targetGrid to -1 (`NetProtocol.h:321-326`). A drop of a bag item onto any
equip cell sends -1, whichever cell it is (`UIEquipForm.cpp:1231-1253`). A double-click sends -1, a right-click -2
(`UIItemCommand.cpp:2048-2076`).

**Our client**

- `UseBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/UseBagItemEncoder.cs`) takes
  `UseBagItemCommand(worldId, bagSlot)` and writes an `ItemUseRequest` with target -1. The packet id comes from the
  same counter as MOVE. Registered at `ServerConnection.Messages.cs:49-50`.
- `EquipBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/EquipBagItemEncoder.cs`) takes
  `EquipBagItemCommand(worldId, bagSlot, isSecondSlot)` and writes an `ItemUseRequest` with target -2 when
  `isSecondSlot`, else -1. The packet id comes from the same counter as MOVE. Registered at
  `ServerConnection.Messages.cs:47-48`.
- The two commands write the same bytes when the use has no target item and the equip has no second slot: target
  -1. The server selects use or equip from the item's links.
- `OpenPKO.Client.Cli` sends `UseBagItemCommand` for the `use <bag slot> [timeout]` step, for any item. The step ends at
  the next KITBAG NotiAction of its own character or at an ITEM_FAILED, and fails at the time limit. Checked on
  2026-10-03 against the test server, as `Observer`: `&make 481,1` then `use` on its bag slot equipped the new glove,
  and the worn glove went to that bag slot.
- `CharacterInventory` (`CharacterInventory.cs:105-128`, rule at `:187-212`):
  - A bag item fits a slot from its `equipSlots`, read up to the first negative value. The default slot is the first
    free fitting slot, else the first fitting slot. The second slot is slot 6 for type 1 and slot 8 for type 26.
  - `CanEquipBagItem(source, slot, items)` is true only for the default slot and the second slot: the two slots the
    server can fill. A ring with ring 1 full and ring 2 empty fits ring 2 only; a bracelet fits one slot only.
  - `EquipBagItem(source, slot, items)` sends -2 for the second slot when it is not also the default slot, else -1.
    `EquipBagItem(source, items)` sends -1. `CanEquipBagItem(source, items)` is its rule.
  - Both give `null` when the bag is locked (also while an unlock waits), the source is empty or outside the
    capacity, or the item is not in the item table or fits no link.
  - The inventory does not change until the LOOK and KITBAG syncs.
- `CharacterInventory` use rule (`CharacterInventory.cs:257-294`):
  - `IsUsable(item)`: the item has a use script (`scriptEffect` not "0"), its first equip link is -1 (or it has no
    link list), which is the server's rule for a consumable, and it is not type 71 (skill item), type 66 or items
    864-866 (they ask for a target item).
  - `UseBagItem(source, items, now)` gives `null` when the bag is locked (also while an unlock waits) or sorts, the
    source is empty or outside the capacity, the item is not in the item table or not usable, or the item's
    cooldown runs. Else it starts the cooldown of the item id for `cooldown` seconds and gives the command.
  - `CooldownLeftOf(itemId, now)` gives the part of the cooldown that is left, 1 to 0. The cooldown belongs to the
    item id, so every bag slot with that item is blocked.
  - The inventory does not change until the KITBAG sync.
- The sender is `InventoryWindow`:
  - A bag drag switches the window to the tab that shows the item's first fitting link (`ShowFittingTab`,
    `InventoryWindow.cs:317-338`), and every visible equip cell shows the bag's drop ring (`CanEquipBagItem`) or
    dims to 35 % (`ShowEquipmentDropHints`, `:345-368`). A drag of an item that fits no link dims nothing.
  - A drop on a ringed equip cell emits `BagItemEquipToSlotRequested` (`DropOnEquipmentSlot`, `:796-802`).
  - A double-click on a bag cell (`ClickBagItem`, `:668-685`) emits `BagItemEquipRequested` for an item that fits a
    link, else `BagItemUseRequested`.
  - The right-click menu (`ShowItemMenuEntries`, `:705-728`) shows Use for a usable item and Equip for an item that
    fits a link. Use is disabled while `CanUseBagItem` is false (locked bag, cooldown), Equip while
    `CanEquipBagItem` is false (locked bag). The entries emit the same two signals.
  - Each frame, every bag cell shows the cooldown of its item id as a fill from the bottom of the cell, and an open
    menu updates its entries
    (`ShowCooldowns`, `:399-412`; `ItemCell.ShowCooldown`), `rgba(0,0,0,.55)`.
  - `HudScreen` passes the signals on to `WorldScene.UseBagItem`, `EquipBagItem` and `EquipBagItemToSlot`
    (`WorldScene.cs:535-557`).

**Server reaction.** `Cmd_UseItem` (`CharacterCmd.cpp:688-732`), then `Cmd_UseEquipItem` (`:737-922`) for an item
with links:

- ITEM_FAILED KBLOCK when the kitbag is locked (trade or stall), locked with the security code, the character reads a
  book, or it has a stall.
- ITEM_FAILED NONE for an empty source; EXPIRATION for an expired item.
- ITEM_FAILED STATE when item actions are not allowed; the `CanEquipItem` codes: level 9, job 10, body 14 (checked on
  `Observer`, ticket 04).
- ITEM_FAILED KBFULL when every fitting link is full and the bag has no free slot.
- The item leaves the bag; the item in the link, and the items in its need-links (the other hand of a two-handed
  item), go to the first free bag slots through `Cmd_UnfixItem`. On a failure there the item goes back to its bag slot.
- Success: LOOK NotiAction SWITCH to the eyeshot (`SynLook`, `:903-906`), KITBAG NotiAction with sync type EQUIP to
  self (`:908`), and the attributes.

For an item with no link (`szAbleLink[0] == -1`, `:723-724`), `Cmd_UseExpendItem` (`:927-1055`):

- No reply at all when any player used a consumable less than 200 ms before: one static time for the whole server,
  and the function gives SUCCESS.
- ITEM_FAILED STATE when item actions or item use are not allowed; NONE for an empty source, or a target item with
  a per-item lock (with a system notice).
- ITEM_FAILED UNUSE for a type 36 scroll on a ship, for `szAttrEffect` "0", and when the script calls
  `UseItemFailed`. The scripts (`resource/script/calculate/ItemEffect.lua`) run as `(role, item, targetItem)` and
  check level, HP, cooldowns of their own and the map; most send a system notice with the reason first.
- A script that gives a mission ends with SUCCESS and nothing more.
- Success: one item leaves the bag, KITBAG NotiAction with sync type SYSTEM to self, and the attributes with
  `ATTRSYN_ITEM_MEDICINE` (`AttributeChangeReason.ItemUse`). A type 36 scroll is not taken by C++: its script
  (`Ticket`, `ItemEffect.lua:914-954`) deletes it and calls `MoveCity`, which sends a new `EnterMap` (516).
- [ItemUseNotice (550)](items.md#itemusenotice-550) to the eyeshot when the item has a use effect (`:728-729`,
  `SynItemUseSuc`).

**Checked** on 2026-09-28 against the local stack, as `Observer`: a drop of ring 2 onto an empty bag slot put it
there; a Gold Ring dropped on ring 2 (ring 1 full) went to link 8; a double-click of a ring with both ring links full
replaced ring 1; a ring dropped on ring 2 with both full (-2) replaced ring 2; an aura dragged from the Gear tab
switched to Apparel and went to the ringed link.

**Gaps:**

- The server takes no link. A drop on a fitting link the server would not fill cannot be sent, so that link has no
  ring: a bracelet with both links empty or both full fits bracelet 1 only.
- The client reads 9999 and 9998 links as empty (`EquipmentMapper`). The server counts them as filled. The default
  slot the client shows can differ from the one the server picks when a two-handed item or a body item holds a link.
- A right-click does not send -2. It opens the item menu (Use, Equip, Delete, Throw, Lock, Unlock).
- No target item is sent: type 66 and items 864-866 are not used. Type 71 does not cast its skill.
- The client cooldown starts when the use is sent, also when the server refuses it. A use inside the server's
  200 ms throttle gets no reply, and the cooldown runs all the same.
- A type 36 scroll is used up and the server moves the character, but the second `EnterMap` has no subscriber in
  the world scene and is dropped: the client stays on the old map.

### ITEM_POS (12)

**Payload:** `i16 srcGrid, i16 srcNum, i16 tarGrid` (`CharacterPrl.cpp:2303-2312`). Original client:
`ProCirculateCS.cpp:211-221`.

**Original client.** `CEquipMgr::evtSwapItemEvent` (`UIEquipForm.cpp:1417-1463`) sends a drag between two bag slots
with srcNum 0. With Shift held on a stack of more than one, and a target that is empty or holds the same item, it first
opens a number box (`:1446-1455`), filled with the whole stack. `_evtSplitItemEvent` (`:1465-1477`) sends the number
typed. The drag also works on a ship's hold, with the ship's world id.

**Our client**

- `MoveBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/MoveBagItemEncoder.cs`) takes
  `MoveBagItemCommand(worldId, sourceSlot, count, destinationSlot)` and writes an `ItemMoveRequest`. The packet id comes
  from the same counter as MOVE. Registered at `ServerConnection.Messages.cs:45-46`.
- The commands come from `CharacterInventory` (`src/OpenPKO.Client/Inventory/CharacterInventory.cs:77-105`):
  - `MoveBagItem(source, destination)` sends the whole stack as the count. The server treats it the same as the
    original's 0.
  - `SplitBagItem(source, count, destination)` sends 1 to stack − 1, onto an empty slot or a stack of the same item.
  - Both give `null`, and nothing is sent, when the bag is locked (also while an unlock waits), the source is empty,
    source and destination are the same, or a slot is outside the bag capacity.
- The inventory does not change when the command is sent. It changes only on the KITBAG SWITCH that follows.
- The sender is `InventoryWindow` (`src/OpenPKO.Client/Inventory/InventoryWindow.cs:428-640`). Each bag cell forwards its
  drag and drop to the window. A drag starts only where `CanMoveBagItemFrom` is true: an item inside the capacity of an unlocked bag. A drop is allowed where
  `CanMoveBagItem` is true. A drop with Shift held, where `CanSplitBagItem` is true, opens `QuantityPopup`
  (`src/OpenPKO.Client/UI/QuantityPopup.cs`), filled with half the stack and limited to stack − 1. Any other drop sends a
  move. `HudScreen` passes the signals on to `WorldScene.MoveBagItem` and `SplitBagItem` (`WorldScene.cs:502-516`),
  which send the command if the inventory gives one.

**Server reaction.** `Cmd_ItemSwitchPos` (`CharacterCmd.cpp:1589-1616`):

- ITEM_FAILED STATE when item actions are not allowed (`GetActControl(enumACTCONTROL_ITEM_OPT)`).
- ITEM_FAILED KBLOCK when the kitbag is locked (trade or stall), locked with the security code, or the character reads
  a book.
- `CKitbag::Regroup` (`Libraries/common/src/Kitbag.cpp:465-567`):
  - a slot outside the capacity: ITEM_FAILED KBRANGE
  - an empty source: ITEM_FAILED NONE
  - srcNum 0, or more than the stack, means the whole stack
  - the same item in both slots, with free room, no expiration on either, and the same tradable flag: up to srcNum
    items move onto the target, up to its stack limit. Else the two slots swap.
  - an empty target: srcNum items move there
  - another item in the target: the two slots swap, whatever srcNum is
- Success: KITBAG NotiAction SWITCH to self with the changed slots (`CharacterCmd.cpp:1607`).

**Gaps:**

- A split of the whole stack is not offered: the popup stops at stack − 1. The original number box allows the whole
  stack.
- A Shift drop onto a stack of another item sends a plain move (a swap), the same as the original.
- A ship's hold cannot be used: the client has no ship hold window.

### ITEM_DELETE (13)

**Payload:** `i16 grid` (`CharacterPrl.cpp:2325-2334`). There is no count: the server always deletes the whole stack.
Original client: `ProCirculateCS.cpp:223-233`.

**Original client.** Delete in the right-click menu of a bag item opens a Yes/No box, then sends the slot
(`_evtDeleteItemYesNoEvent`, `UIEquipForm.cpp:1255-1262`). `DeleteSelectedItems` (`:125-156`) deletes each selected
item, and skips one whose item table does not allow a delete. The original has no Delete key.

**Our client**

- `DeleteBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/DeleteBagItemEncoder.cs`) takes
  `DeleteBagItemCommand(worldId, bagSlot)` and writes an `ItemDeleteRequest`. The packet id comes from the same
  counter as MOVE. Registered at `ServerConnection.Messages.cs:55-56`.
- `CharacterInventory.DeleteBagItem(source, items)` (`CharacterInventory.cs:133-141`) gives the command when
  `CanDeleteBagItem` is true: a bag that is not locked (also while an unlock waits, and during a sort), an item inside
  the capacity, an item in the item table, and no Delete restriction (`ItemTooltipMapper.RestrictionsOf`): the item table
  allows a delete and the item has no item lock. The tooltip's "Can't delete" chip uses the same rule. Else it gives
  `null` and nothing is sent. The bag does not change until the KITBAG THROW sync.
- The sender is Delete in the right-click menu of a bag item (`InventoryWindow.cs:635-713`). The entry is disabled
  when `CanDeleteBagItem` is false. It opens `ConfirmPopup` "Delete item", "Delete <name>? It will be gone for
  good." (with "N × " before the name for a stack), a red Delete pill and Cancel. The design says "Destroy" and
  "Keep"; the user chose "Delete" and "Cancel" (2026-09-29).
  Delete emits `BagItemDeleteRequested`; `HudScreen` passes it on to `WorldScene.DeleteBagItem`
  (`WorldScene.cs:582-588`).

**Server reaction.** `Cmd_DelItem` (`CharacterCmd.cpp:1618-1730`):

- ITEM_FAILED KBLOCK when the kitbag is locked by a trade or stall, locked with the security code, or the character
  reads a book (`:1624-1637`); STATE when item actions are not allowed (`:1631-1632`).
- ITEM_FAILED NONE for an empty slot or an unknown item (`:1645`).
- ITEM_FAILED UNDEL when the server item table does not allow a delete, or the item has a database id
  (`:1647-1655`, `:1689-1692`).
- A ship deed (type 43) removes its ship (`BoatClear`, `:1664-1672`), and the ship data is saved as deleted
  (`:1708-1715`).
- Success: the whole stack leaves the bag, KITBAG NotiAction with sync type THROW to self (`:1706`).

**Checked** on 2026-09-29 against the local stack, as `Observer`, in a windowed run of the client: the right-click
menu showed Delete and Throw enabled for a Country Cap, only Delete for an Exploring Chest (not tradable), and neither
for a Vessel Deed; Lock was enabled and Unlock disabled in the unlocked bag. Delete on the Country Cap opened
"Destroy Country Cap? It will be gone for good.", the words before the change to "Delete", and the confirm emptied its
slot. A console tool's delete of an empty slot gave `00000002 00000003 0F 0001` (ITEM_FAILED NONE).

**Gaps:**

- The Delete key does nothing (user decision, 2026-09-29, ticket 11): the bag has no selection, and the original has
  no Delete key.
- Delete in the menu while the bag is locked was not run live: the security codes of the test characters are not
  known. The unit tests cover it.

### EVENT (18)

**Payload:** `u32 targetId, i32 targetHandle, u16 eventId` (`CharacterPrl.cpp:2478-2492`). Original client:
`ProCirculateCS.cpp:283-296`. eventId is the event record id (`objevent.txt`), not the raw id of the EntityEvent block.

**Original client.** A scene event comes on a ground item ([ItemBeginSee](view.md#itembeginsee-506)) or a character.
`stNetEvent::Exec` (`NetProtocol.cpp:2795-2817`) makes a `CEvent` from the `objevent` row and shows the born effect.
Over the item, the cursor is the `sCursor` of the row when `chMainChaType` allows the controlled character (0 all, 1
on foot, 2 ship), else `forbid` (`WorldScene.cpp:62-72, 945-957`). A click with arouse type click (all four rows of
`objevent.txt`) walks onto the item (`CMouseDown::ActEvent`, `MouseDown.cpp:637-677`). `CEventState::_Start`
(`STNpcTalk.cpp:114-129`) sends EVENT when the character is within 200 cm. ACTION type events send EVENT (18), ENTITY
type events send `CMD_CM_ENTITY_EVENT` 345 (`Event.cpp:52-80`). Arouse type distance (no row uses it) triggers when
the character comes within the radius (`Event.cpp:27-49`, `WorldScene.cpp:319`).

**Our client**

- `TriggerSceneEventEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/TriggerSceneEventEncoder.cs`) takes
  `TriggerSceneEventCommand(worldId, targetId, targetHandle, sceneEventId)` and writes an `EventRequest`. The packet
  id comes from the same counter as MOVE. Registered at `ServerConnection.Messages.cs:46-47`.
- Hover: `PlayerController.ShowWorldHover` picks a `SceneEventMarker` before an NPC (`SceneEventPicker`, which
  shares `BoundsPicker` with `CharacterPicker`). It shows `PickedSceneEvent.Cursor`: the `cursor` of the
  `scene-events.json` row (`land` for a portal) when the event is clickable, else `forbid`.
  `SceneEventSpot.IsClickableBy` needs an ACTION kind row with trigger click that the player can use (on foot or on a
  ship).
- Click: a click on a scene event that is not clickable is a ground click, as in the original. Else
  `PlayerController` emits `SceneEventClicked` with the world id of the item (`PlayerController.cs:116-123`), and
  `WorldScene.ClickSceneEvent` (`WorldScene.cs:1001-1013`) starts `SceneEventRequest`. When the player stands within
  2 m, it sends at once. Else the player walks onto the item (`MoveToReachable`). `SceneEventRequest.Update`, called
  each frame, sends when the walk has ended within 2 m. The walk has ended when `PredictedMotion.IsMoving` is false:
  the local path is done and the server has ended the move. The server position lags the predicted one, and the server
  checks 350 cm, so a send during the walk can fail. The original also sends after the move state ends
  (`MouseDown.cpp:667-674`).
- The request ends with no send when the walk ends further than 2 m away, the item goes out of view, the player clicks
  the ground or an NPC, or the map switches.
- Sound: when the request sends, `WorldScene` plays the sound of the row (`soundPath` of `scene-events.json`, musicinfo
  147 = `music/sound/combat/108.wav` for a portal) at the position of the event, through `PositionalSound`: only within
  14 m of the camera focus, at full volume. The original plays it in `CEvent::ExecEvent` before the switch on the event
  type, for ACTION and ENTITY rows (`Event.cpp:63-66`).

**Server reaction.** `CCharacter::ExecuteEvent` (`Character.cpp:4782-4843`):

- No reply when the target is not a live entity (`CharacterPrl.cpp:2482-2488`) or the character is more than
  `defRANGE_TOUCH_DIS` = 350 cm from it (`Character.cpp:4790`, `CompCommand.h:457`). The eventId is not checked.
- Static map entry: `SwitchMap` to the target of the `swhmap` row (`Character.cpp:4795-4802`). EndSee and ItemEndSee
  for all in view, then [EnterMap](view.md#entermap-516) with enter type **Edge** (`CharacterCmd.cpp:114-118`), on
  the same map or after the gate moves the player to another game server.
- Dynamic map entry (`Character.cpp:4803-4835`): a system notice when the copy is closed or full; Lua
  `check_can_enter_<map>` can refuse with its own notice (Dark Swamp: level 40-55); else Lua `begin_enter_<map>`,
  which calls `MoveCity` and so `SwitchMap`.
- Map-edge exits are for ships only. `CCharacter::AfterStepMove` (`Character.cpp:1552-1618`) switches a ship that
  comes within 50 m of the east or west map edge: garner to magicsea, magicsea to darkblue or garner, darkblue to
  magicsea. The target position is 60 m inside the other edge, with the same Y. The client sends nothing for it: it
  gets EnterMap with enter type Edge and the ship as the main character, which [EnterMap](view.md#entermap-516)
  handles.
- Our client: the original puts a row of whirlpools (scene object 6) on every edge of these maps, 6-50 m past the
  switch line and out of a ship's view. On the four switch edges, the map converter moves each whirlpool past the line
  onto it (`SeaMapSwitch`), so the player sees where the ship goes to the next map. The rows on the other edges stay.
- The original shows no loading screen for an Edge switch while the world is open: only Carry calls `Loading`
  (`NetProtocol.cpp:1284-1292`). `WorldScene.SwitchMap` also shows it only for a Carry switch to another map.

**Checked** on the test server:

- A console tool 2 m from a static portal sent `<worldId> <packetId> 12 B00028C4 03000000 0001`. The server sent
  505 and 507 for all in view, then EnterMap to the target map and position of the `swhmap` row, enter type Edge.
- In the Godot client a few metres from the same portal: the ring showed at the portal, a click walked the player to
  it, and the client switched to the target map and position. The ring of the return portal showed at the arrival
  place.
- A dead character sends no move the server accepts (`CharacterPrl.cpp:1966-1973`), so it cannot walk to a portal.

**Gaps:**

- The trigger effect of the row (399) does not play. The original plays it on the player's character
  (`Event.cpp:58-61`).
- Arouse type distance is not implemented. No row of `objevent.txt` uses it.
- Entity type events and scene events on characters are in [EntityEvent (345)](#entityevent-345).
- The original blocks a second click on the same event for `DELAY_TIME` (`MouseDown.cpp:653-657`). We have no delay.
- The hover cursor was not checked live.

### STOP_STATE (20)

**Type:** C→S game, BeginAction 6, action 20. Writer: `StopStateRequest` (`Messages/Play/StopStateRequest.cs`).

**Payload:** `i16 stateId` (`CharacterPrl.cpp:2177`). Original client: `ProCirculateCS.cpp:132-141`.

**Original client.**

- `CSkillCommand::UseCommand` (`UISkillCommand.cpp:103-137`): a use of a toggle skill while it is on (`GetIsActive`:
  the state list of the main character has `nStateID`, `UIEquipForm.cpp:1666`) sends the state id of the skill. The
  only check before it is `GetIsUse` (not passive). No SP, cooldown, state restriction or pose.
- The console commands `unhide` (43), `unshield` (83) and `unstate <id>` (GM keys only) send it
  (`GameAppMsg.cpp:1400-1426`).

**Server reaction.** `CCharacter::BeginAction` (`CharacterPrl.cpp:2167-2184`):

- No reply when the character has no map, the id has no state row, or the row has `bCanCancel` 0. Only 43, 83, 99,
  100 and 101 have `bCanCancel` 1 (`isCancelable` in `skill-states.json`).
- Else `DelSkillState` removes the state with notice: [SkillStateSync 511](skill-states.md#skillstatesync-511) with
  the new list to the eyeshot. Nothing else: no fight stop and no cooldown change.

**Our client**

- `RemoveSkillStateEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/RemoveSkillStateEncoder.cs`) takes
  `RemoveSkillStateCommand(worldId, stateId)` and writes a `StopStateRequest`. The packet id comes from the same
  counter as MOVE. Registered at `ServerConnection.Messages.cs:63-64`.
- The sender is `PlayerAttack.UseSkill` (`PlayerAttack.cs:183-212`): when the skill has a `cast.toggleStateId` and
  the state list of the main character has that state (`SkillStateList.HasToggleState`), it sends the command with
  the world id of the main character and returns. It runs before `CastCheck.CheckArmPress`, so the use skips the bank,
  state restriction, active, SP, energy and cooldown checks, starts no cooldown, plays no pose, keeps the armed skill
  and the attack. The callers are the hotbar slot key and click (`Hotbar.Use`), the skill window row double click
  (`WorldScene.UseSkill`) and an item use with a skill (`PlayerAttack.UseSkillItem`).
- The client changes nothing itself: the toggle frame goes when a state list without the state comes.

**Checked** on 2026-11-06 against the test server with `GM1` (a scratch tool on `OpenPKO.Client.Cli`): `cast 123 self`
gave state 43 in the SKILL_TAR block, then a 511 each second. The client sent `0000000F 00000002 14 002B`, and the
server sent a 511 with no states 34 ms later.

**Gaps:**

- The `cast` step of `OpenPKO.Client.Cli` sends a SKILL action, not STOP_STATE: the CLI has no skill table, so it cannot
  know the toggle state of a skill.
- The console commands `unhide`, `unshield` and `unstate` are not ported. The port has no console.

### SHORTCUT (25)

**Type:** C→S game, BeginAction 6, action 25. Writer: `ShortcutRequest` (`Messages/Play/ShortcutRequest.cs`).

**Payload:** `u8 index, u8 type, i16 gridId` (`ProCirculateCS.cpp:247-257`). The original client also has a second
grid id in its struct, commented out in the writer.

| Field | Values |
|---|---|
| index | slot 0-35 (`SHORT_CUT_NUM` = 3 × 12, `CompCommand.h:460-462`): 0-11 main bar page 1, 12-23 main bar page 2, 24-35 second bar |
| type | 0 empty, 1 item, 2 fight skill, 3 life skill, 4 sail skill (`CompCommand.h:463-466`) |
| gridId | the bag cell for an item, the skill id for a skill, 0 for an empty slot |

**Original client.** The packet goes with the world id of the human, also on a ship
(`CS_BeginAction(g_stUIBoat.GetHuman(), ...)`). Senders in `UIEquipForm.cpp`:

- `FastChange` (`:750-771`): a drop on a slot. A slot to slot drag sends the target, then the source.
- `RefreshServerShortCut` (`:1132-1162`): after bag moves, one packet for each slot that differs from the last sent
  copy.
- `DelFastCommand` (`:1194-1213`): a slot dragged out to the world, type 0.

**Our client**

- `SetHotbarSlotEncoder` (`src/OpenPKO.Client.LegacyBridge/Play/SetHotbarSlotEncoder.cs`) takes
  `SetHotbarSlotCommand(worldId, index, HotbarSlot(type, gridId))` and writes a `ShortcutRequest`. The command
  refuses an index outside 0-35. The packet id comes from the same counter as MOVE.
- `Hotbar` (`src/OpenPKO.Client/Features/Hotbars/Hotbar.cs`) sends it with the world id of the player
  character (also on a ship): a skill dropped on a slot (type from `category`: `fight` 2, `landLife` and `seaLife` 3,
  `sail` 4), a slot to slot drag (target first, then source; a drag onto an empty slot sends the empty source), a
  slot dragged out to the world (type 0), and at each EnterMap a skill slot whose skill is not in the skill bag
  (type 0). The `HotbarView` HUD component calls it.
- Item slots (type 1, grid id = bag cell). A bag item dropped on a slot sends the slot. At each EnterMap, an item slot
  whose bag cell is empty sends type 0. After each [KITBAG](#kitbag-6-kitbagtmp-28-bank-26-guildbank-30) sync,
  `WorldScene.ChangeBag` calls `Hotbar.FollowBag(sync type)`. An item slot keeps the item that its cell held
  before the sync:
  - the cell still holds that item id (a part of the stack moved or was used): no change;
  - a cell that gained that item id (a move, a swap, a merge into a different stack): the slot goes to that cell;
  - EQUIP and the cell holds a different item now (the old equipment came back into the cell): no change;
  - SYSTEM (an item use) or TO_NPC (`DelBagItem`, which the skill item scripts call): the slot goes to the stack of
    that item in the lowest bag cell, else it is cleared;
  - else (THROW: throw and delete, FROM_NPC: sell, TRADE, BANK and the rest): the slot is cleared.

  The bar then sends one packet for each slot that differs from the copy that the server holds. During a bag sort it
  sends nothing; the last move echo, a failed item action or a bag lock sends the changed slots one time.
- A use of an item slot goes through the bag use path: `WorldScene.UseHotbarItem` equips equipment
  ([ITEM_USE](#item_use-11), a right click asks for the second slot, `sTarGridID = -2`) and else calls
  `UseBagItem` (a skill item casts its skill).
- `OpenPKO.Client.Cli` step `set-hotbar-slot <index> <type> <grid id>` sends one packet.

**Server reaction.** `CharacterPrl.cpp:2431-2442`. The routing (`:297-308`) sends the packet to the controlled
character or to the main character with that world id, so the human id gets to the main character while it sails.

- No reply in any case. An index outside 0-35 is ignored with no log.
- The server does not check the type or the grid id, and allows duplicates. It stores the two values in
  `m_CShortcut` of the main character. It saves the bar with the character (`character.shortcut`, text
  `type,grid;` × 36) at a map change, at logout and on the save timer, not at each packet.
- It never changes a slot itself and sends the bar only in [EnterMap](view.md#entermap-516). `SynShortcut`
  (`Character.cpp:5308-5316`, a NotiAction SHORTCUT with the 36 slots) has no call site.

**Checked** on the test server (2026-11-02, `admin4` / `GM4`, `OpenPKO.Client.Cli`): `set-hotbar-slot 3 2 25` (skill 25 is
the default skill of GM4), then `quit`, then a new login: the EnterMap of the new login held type 2, grid id 25 at
index 3.

**Gaps:**

- The slot packet while the character sails was not run live.
- SYSTEM and TO_NPC also come when a script takes items (a quest hand-in, `TakeItem`) and when goods go into a ship
  (`PackBag`, `Character.cpp:6486`). A stack that leaves the bag in these ways moves its slots to the next stack, as a
  use does.

### BANK (26)

**Payload:** `u8 srcType, i16 srcGrid, i16 srcNum, u8 tarType, i16 tarGrid` (`CharacterPrl.cpp:2340-2355`). A type is 0
for the bag and 1 for the bank.

**Original client.** `UIBankForm.cpp:89-230` starts the moves and `ProCirculateCS.cpp:320-340` writes them. Between the
bag and the bank, a single item goes at once with srcNum 1, and a stack opens a number box. A move inside the bank has
srcNum 0.

**Our client**

- `MoveBankItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Bank/MoveBankItemEncoder.cs`) takes
  `MoveBankItemCommand(worldId, StorageMove)` and writes a `BankMoveRequest`. A `null` target slot is written as -1
  (`BankMove.FirstFreeGridId`).
- `BankMoveMapper` (`src/OpenPKO.Client.LegacyBridge/Storage/BankMoveMapper.cs`) makes the fields of the move. The
  [vault move](guild.md#guild-bank-action-6414) uses it too.
- `ItemStorage` gives the moves: `Deposit` and `Withdraw` with 1 to the full stack, `Rearrange` with count 0. None
  while the bag is locked or while the client sorts it. `Deposit` and `Withdraw` also give none when no slot of the
  other side has room for any part of the stack: the server sends no message for that case.
- `StorageGrid` (`src/OpenPKO.Client/Features/Storage/StorageGrid.cs`) starts them. A drag moves the full stack to the slot.
  A drag with Shift between the bag and the bank asks for the count of a stack of more than one. Shift + left click on a
  bag item or a bank item moves the full stack to the other side at the release, if no drag started. The "Deposit" entry
  of the item menu of the bag (`InventoryWindow`) and the "Withdraw" menu of a bank item ask for the count of a stack of
  more than one. Shift + left click and the two entries name no target slot.
- `WorldScene.SendBankMove` sends the move, or writes the system message for a locked bag, a full bank or a full bag.
- No slot changes when the command is sent. The slots change on the syncs that follow.

**Server reaction.** `Cmd_BankOper` (`CharacterCmd.cpp:1883-2012`). Each failure comes as ITEM_FAILED:

- KBLOCK when the source or target grid is locked, when the source is the bag and has the security lock, or when the
  character reads a book. So the server permits a withdrawal while the bag has the security lock.
- DISTANCE when no bank is open. There is no check of the distance to the NPC.
- TYPE when the script `OnBankItem` (`Addons/gameserver.lua:9`) refuses the deposit: item types 43, 45 and 46, and
  item 682.
- Inside the bank, srcNum 0 means the full stack, and a target with a different item swaps with the source
  (`CKitbag::Regroup`, `Libraries/common/src/Kitbag.cpp:465`). Then a [BANK sync](#kitbag-6-kitbagtmp-28-bank-26-guildbank-30).
- Between the two sides, the items go to the chosen slot if it is empty or takes the stack, then to stacks of the same
  item, then to free slots (`CKitbag::Push`, `Kitbag.cpp:622`). Two syncs of the type BANK follow, the source side
  first.
- When a part or nothing fits, the rest goes back to the source slot. The server reports no failure and sends no
  message.

**Gaps:**

- The server permits a part of a stack in a move inside the bank. The client always moves the full stack.
- No move was run live.

### CLOSE_BANK (27)

**Payload:** none (`CharacterPrl.cpp:2356-2360`).

**Original client.** `UIBankForm.cpp:53` sends it when the bank form closes. The guild bank form sends it too
(`UIGuildBankForm.cpp:98`).

**Our client**

- `CloseBankEncoder` (`src/OpenPKO.Client.LegacyBridge/Bank/CloseBankEncoder.cs`) takes `CloseBankCommand(worldId)` and
  writes a `CloseBankRequest`.
- `BankSession.Close` gives the command one time for each open bank. The close button, Esc, the close of the bag, a
  death, a switch between the character and a ship, and the open of a trade, a stall or a window of another NPC send
  it.
- A map change and a lost connection close the window and send nothing. The server closes the bank itself at the map
  entry (`CharacterCmd.cpp:162`).
- While the bank is open, `CastCheck.IsBankOpen` stops skills, and the player menu does not open.

**Server reaction.** `CPlayer::CloseBank` (`Player.cpp:995`) clears the bank NPC of the player. No reply. While the bank
NPC is set, the server refuses skills (`CharacterPrl.cpp:2076-2083`), a ship launch (`CharacterPrl.cpp:569`) and a trade
between players (`CharTrade.cpp:108, 311, 379`).

**Gaps:**

- The server source does not stop the walk or the use of items while the bank is open: `CPlayer::OpenBank`
  (`Player.cpp:919-937`) does not call `TradeAction`, and `CPlayer::BankCanOpen` (`Player.cpp:875`) has no caller.
- No close of the bank by the server at a death was found in the source.
- No close was run live.

### KITBAGTMP_DRAG (29)

**Payload:** `i16 srcGrid, i16 srcNum, i16 tarGrid` (`CharacterPrl.cpp:2314-2324`). srcGrid is a temporary-bag slot,
tarGrid a bag slot. Original client: `ProCirculateCS.cpp:365-374`.

**Original client.** A drag from the temporary bag onto the bag grid calls `CStoreMgr::PopFromTempKitbag`
(`UIGlobalVar.cpp:406-411`, `UIStoreForm.cpp:905-933`). A single item goes at once with srcNum 1. A stack of more than
one opens a number box first; `_evtDragItemsEvent` (`:936-948`) sends the number typed. The original has no Take all,
and no drag in the other direction.

**Our client**

- `TakeTemporaryBagItemEncoder` (`src/OpenPKO.Client.LegacyBridge/Inventory/TakeTemporaryBagItemEncoder.cs`) takes
  `TakeTemporaryBagItemCommand(worldId, temporarySlot, count, bagSlot)` and writes a `TemporaryKitbagDragRequest`.
  A `null` bag slot is written as -1 (`FirstFreeGridId`). The packet id comes from the same counter as MOVE.
  Registered at `ServerConnection.Messages.cs:51-52`.
- The commands come from `CharacterInventory` (`src/OpenPKO.Client/Inventory/CharacterInventory.cs:107-144`):
  - `TakeTemporaryBagItem(source, destination, items)` sends the whole stack to one bag slot: an empty slot, or a stack
    that the server merges with (`StacksOnto`: the same item, room below the item's stack limit, no expiration on
    either, the same tradable flag).
  - `SplitTemporaryBagItem(source, count, destination, items)` sends 1 to stack − 1 items, to the same targets.
  - `TakeAllTemporaryBagItems()` sends one command for each filled temporary slot, the whole stack and bag slot -1.
  - All three send nothing while the bag is locked (also while an unlock waits). `CanTakeAllTemporaryBagItems` is false then,
    and when the temporary bag is empty.
- Neither bag changes when the command is sent. They change only on the KITBAG and KITBAGTMP syncs that follow.
- The senders are in `InventoryWindow` (`src/OpenPKO.Client/Inventory/InventoryWindow.cs`). Each temporary-bag cell
  forwards its drag to the window. A drag starts only where `CanTakeTemporaryBagItemFrom` is true; a bag cell accepts
  the drop, with the drop ring, where `CanTakeTemporaryBagItem` is true. A drop with Shift held, where
  `CanSplitTemporaryBagItem` is true, opens the same `QuantityPopup` as the bag split (half the stack, limited to
  stack − 1). A temporary-bag cell accepts no drop. The
  gold Take all pill in the temporary-bag header is disabled while `CanTakeAllTemporaryBagItems` is false. `HudScreen`
  passes the signals on to `WorldScene.TakeTemporaryBagItem`, `SplitTemporaryBagItem` and `TakeAllTemporaryBagItems`
  (`WorldScene.cs:542-564`), which send the commands the inventory gives.

**Server reaction.** `Cmd_DragItem` (`CharacterCmd.cpp:1438-1472`):

- ITEM_FAILED KBLOCK when the bag is locked with the security code (`:1440-1441`) or the character reads a book
  (`:1444-1445`). Unlike ITEM_POS, it does not check `GetActControl` or the trade and stall lock here.
- ITEM_FAILED NONE when the temporary slot is empty (`:1448-1449`) or holds an unknown item (`:1450-1452`).
- It pops srcNum items from the temporary slot; 0 or the whole stack means the whole stack (`CKitbag::Pop`,
  `Libraries/common/src/Kitbag.cpp:915-983`). It pushes them into the bag at tarGrid (`CKitbag::Push`,
  `Kitbag.cpp:622-827`):
  - an empty target takes the items
  - a target with the same item, room, no expiration on either and the same tradable flag takes as many as fit
  - the rest, and all items for any other target (another item, or -1), go first onto stacks of the same item, then
    into the first free slots
- Then KITBAG SWITCH to self (`:1459`). The server sends it only when a bag slot changed.
- If items are left over: a system message "Inventory is full!" (`GM_CHARACTERCMD_CPP_00007`), the rest go back to the
  temporary slot, KITBAGTMP SWITCH (`:1465`), and ITEM_FAILED KBFULL (`:1466`).
- Else KITBAGTMP SWITCH (`:1469`).

Captured on 2026-09-29 from the local stack as `T1`, pinned in `ServerConnectionTests`:

- Temporary slot 0 (3 Apples) to empty bag slot 6: KITBAG SWITCH with slot 6 holding 3 of item 1847, then KITBAGTMP
  SWITCH with slot 0 empty. Both carry the request's packet id.
- Temporary slot 1 (2 Elven Fruits) to -1 with no free bag slot: system message 517, KITBAGTMP SWITCH with slot 1
  still holding 2 of item 3116, then `0000000C 00000002 0F 0002` (ITEM_FAILED KBFULL). No KITBAG notice.

**Gaps:**

- A plain drag takes the whole stack; only a Shift drag asks how many. The original asks for every stack, and its
  number box allows the whole stack.
- The drop is allowed only where the item stays in the target slot. A drop on another item is refused, although the
  server would put the item in the first free slot.
- Take all sends one packet for each filled slot, also when the bag is full. Each one the server cannot place gives its
  own ITEM_FAILED KBFULL; the HUD toast shows the last one.
- Take all moves temporary slots 0-15 only. The server holds 32 (see
  [KITBAGTMP](#kitbag-6-kitbagtmp-28-bank-26-guildbank-30)).
- **Server defect:** every push failure after the pop is reported as KBFULL. A trade or stall lock of the bag
  (`CKitbag::Push` fails with its own LOCK error) reads as "bag full". `Cmd_DragItem` also ignores the result of
  `Pop`: a srcNum larger than the stack pushes an empty grid. Our client always sends the stack it shows.

### GUILDBANK (30)

**Payload:** the block of [KITBAG](#kitbag-6-kitbagtmp-28-bank-26-guildbank-30) (`WriteKitbag`,
`CharacterPacket.cpp:168-233`). The world id is the main character, also when the player controls a ship.

**Server.** `CPlayer::SynGuildBank` (`Player.cpp:817-836`), to self. A member with no "View vault" permission
(`emGldPermViewBank`, 4) gets an empty block with the capacity 0, in each situation:

- INIT as the answer to [REQUESTGUILDBANK](#requestguildbank-31) (`CPlayer::OpenGuildBank`, `Player.cpp:986`).
- INIT to each online member of the guild after a successful move of a member, the mover included
  (`CMD_MM_UPDATEGUILDBANK`, `GameAppNet.cpp:1407-1433`). It does not depend on an open window.
- BANK (12) to the mover after its [move](guild.md#guild-bank-action-6414), with the changed slots
  (`CharacterCmd.cpp:1852, 1861`). It comes before the INIT.
- BANK after `CMD_PM_PUSHTOGUILDBANK` (`CharacterPrl.cpp:217`). No sender of `CMD_MP_PUSHTOGUILDBANK` was found.

The server reads the vault from the database for each packet (`CTableGuild::GetGuildBank`, `GameDB.cpp:4349`), and only
the slots that the load fills have the change flag. So INIT names only the slots that have an item. An empty vault has
the capacity 48 and no slots.

**Our reader:** `GuildBankNotice` (`src/OpenPKO.Legacy.Protocol/Messages/Play/GuildBankNotice.cs`).

**Our client**

- `ActionNoticeDecoder` gives `VaultChangedEvent(BagSync)`. The subscriber is `WorldScene.ChangeVault`. `Vault`
  (`src/OpenPKO.Client/Features/Guild/Vault.cs`) gives the sync to its `ItemStorage`: INIT replaces all slots and the
  capacity, each other type replaces the named slots. No window opens. `VaultView`, the Vault tab of `GuildWindow`, shows
  the change if it is open.
- The contents stay for the stay in the world, also with the guild window closed and after a map change. They go away
  when the player leaves the guild (the stop of [5030](guild.md#guild-member-list-5030)) and at a lost connection. A
  return to character select makes a new `WorldScene`.
- The tab shows by the permission of the own row in the guild member list. The capacity 0 does not hide it.
- The sound is the one of a bag sync of the same type: none for INIT, sound 22 for BANK.

**Gaps:**

- The bytes of the `GuildBankNotice` test are built after the server writer (`WriteKitbag`). They are not captured.
- The world id is dropped. The server writes the vault for the main character only.
- The live check that the first INIT names each item of the vault was not run.

### REQUESTGUILDBANK (31)

**Payload:** none (`CharacterPrl.cpp:2361-2368`).

**Original client.** `UIGuildMgr.cpp:683` sends it when the bank tab of the guild form opens, for a member with the
view permission. It names the human character (`g_stUIBoat.GetHuman()`), also at sea.

**Our client**

- `RequestVaultEncoder` (`src/OpenPKO.Client.LegacyBridge/Guild/RequestVaultEncoder.cs`) takes `RequestVaultCommand(worldId)`
  and writes a `GuildBankRequest`. The world id is the character of the player, not the ship.
- `GuildWindow` asks for it one time for each opening with the "View vault" permission, on each tab, and one time when the
  permission comes while the window is open. `WorldScene.RequestVault` sends it.

**Server reaction.** The server takes a BeginAction for the controlled or the main character (`CharacterPrl.cpp:297-310`)
and drops one of a dead character with no message (`CharacterPrl.cpp:1966`). With no guild it sends nothing. Then
`CPlayer::OpenGuildBank` (`Player.cpp:957-993`):

- No view permission: the system message "You do not have permission to view the guild bank."
- The vault cannot be loaded: "Unknown Error".
- Success: a [GUILDBANK](#guildbank-30) sync with INIT. Then `CPlayer::GetGuildGold` (`Player.cpp:939-955`) sends the
  [gold (893)](guild.md#guild-bank-gold-893).

The request works at sea and outside a safe zone, and has no wait. A permission change sets the permission in the game
server before it goes to the members (`CharacterPrl.cpp:738-748`), so a request that follows the change is accepted.

**Gaps:**

- A player that opens the guild window while dead gets no answer. The window shows the last contents.
- No request was run live.

## EntityEvent (345)

`CMD_CM_ROLEBASE + 45` (`NetCommand.h:244`). Client to server. Writer: `EntityEventRequest`
(`src/OpenPKO.Legacy.Protocol/Messages/Play/EntityEventRequest.cs`), encoder `TriggerEntityEventEncoder`
(`src/OpenPKO.Client.LegacyBridge/Play/TriggerEntityEventEncoder.cs`) for `TriggerEntityEventCommand`. Original client:
`CS_EntityEvent` (`PacketCmd_CS.cpp:691-703`), from `CEvent::ExecEvent` for an ENTITY type event (`Event.cpp:71-73`).

**Payload:** `u32 entityId`, the world id of the event entity character.

**Original client.** An event entity is a character with an [EntityEvent](view.md#entityevent): a dock (row 2 of
`objevent.txt`, "Docked", for ships only), a survey event (row 3) or a resource. A click walks to it, and
`CEventState::_Start` sends when the character is within 200 cm (`STNpcTalk.cpp:114-129`).

**Server:** `CharacterPrl.cpp:612-624`. No reply when the entity is not within 10 m of the controlled character
(`SubMap::FindCharacter`, `SubMap.cpp:959-972`) or is not an event entity. Else `CEventEntity::MsgProc` runs. For a
dock, `CBerthEntity::MsgProc` (`EventEntity.cpp:240-245`) calls `CCharacter::BoatBerth` (`Character.cpp:5676-5705`):
`SkillOutBoat` puts the player's character on land at the dock position (`FightAble.cpp:1669-1728`) and `SkillPushBoat` takes the
ship off the map. The client gets, in this order: EndSee 505 for the characters that leave view, a switch BeginSee
504 of the player's character, a CHANGE_CHA NotiAction with its id, the skill bag 510, a PK_CTRL NotiAction and a switch
EndSee 505 of the ship.

**Our client:**

- `CharacterBeginSeeDecoder` maps the EntityEvent of the actor to `CharacterAppearedEvent.SceneEvent`, with the state
  bits taken off (`SceneEventMapper`). `WorldScene.AddCharacterSceneEvent` adds a scene event spot at the character
  position. The spot goes when the character goes.
- The spot of a character shows no ring. The character model is the visual: the dock is character 455 "Landing
  Sign", a flat ring of moving arrows on the water (`0268.glb`). The water draws first of the transparent objects
  (`WaterMaterialReader`, lowest render priority), so the arrows show over it.
- The arrow clip (action set 304) darts in for 25 frames and drifts back for 50, and the original plays it so. The port
  plays the way in and the way back in equal times (1.25 s each), so the loop has no jerk: `RigTableUnit` gives the
  clip a `turnTime` of frame 25, and `RigBaker` maps the clip time through `RigClip.ToSourceTime`.
- `SceneEventSpot.IsClickableBy` takes ACTION and ENTITY rows with trigger click. `SceneEventRequest` sends
  `TriggerEntityEventCommand(spot.WorldId)` for an ENTITY row, in the same walk and range flow as a portal (2 m).
  It plays the sound of the row at the event, as for [EVENT](#event-18).

**Gaps:**

- The survey event (row 3) also sends 345 now. Its server reaction is not documented here.
- The bridge drops the entityId and the entityType of the EntityEvent block, and the event state in the top 4 bits of
  eventId. A dock is always in state 1 (`ENTITY_ENABLE`, `EventEntity.cpp:247-250`).
- The trigger effect of the row does not play.

## EndAction (7)

`CMD_CM_BASE + 7`. Client to server.

**Payload:** empty. The original client writes only the command (`ProCirculateCS.cpp:387-392`).

**Our client**

- `EndActionRequest.Write` writes nothing (`EndActionRequest.cs:18-24`). `StopMoveEncoder` is registered at
  `ServerConnection.Messages.cs:33`.
- The only sender is `PredictedMotion.SendStop` (`PredictedMotion.cs:239-245`), from:
  - `StartMove`, when a new target arrives while the server still runs a move (`:229-234`). The original
    `COneMoveState::StartMove` does the same (`STMove.cpp:827-838`).
  - `Stop()` (`:118-126`), when the player presses another mouse button during cursor-follow
    (`PlayerController.cs:65-73`), and when a click stops the attack (`PlayerAttack.Stop`).
  - `MoveToAttack`, when a click on a monster arrives while the server still runs a move or an attack.
- It is sent at most once per move (`_isStopSent`).

**Server reaction.** `m_CAction.End()` (`Action.cpp:126-165`):

- A running move: `DesireMoveStop`, then `EndMove`, which sets `chRequestState = 1` (`MoveAble.h:78`,
  `MoveAble.cpp:537-544`). The next `OnMove` tick sends a MOVE NotiAction with CANCEL to the eyeshot
  (`MoveAble.cpp:564-590`). `SubsequenceMove` then starts a queued action (`Character.cpp:1622-1649`).
- A running skill: `DesireFightEnd`, which gives SKILL_SRC CANCEL (`FightAble.cpp:253-257`).
- No action runs: nothing happens and no reply is sent (`Action.cpp:128-131`).
- The character is not alive: the request is dropped (`Character.cpp:1685-1690`).
- EndAction never gives a FailedAction.

## FailedAction (520)

`CMD_MC_BASE + 20`. Server to client.

**Payload:** `u32 worldId, u8 actionType, u8 reason`. Server: `FailedActionNoti` (`Character.cpp:1672-1681`).

**To:** self. worldId is the character that ran the request.

**Reasons** (`EFailedActionReason`, `CompCommand.h:237-247`):

| Value | Name | Sent at |
|---|---|---|
| 0 | ACTFORBID | Move: `CharacterCmd.cpp:332, 341, 358`. Skill: `CharacterPrl.cpp:2064` (kitbag locked), `:2080` (bank open); `CharacterCmd.cpp:518` (skill not active or not allowed). Also with type **MOVE** from `Cmd_BeginSkill`: `CharacterCmd.cpp:434, 442` |
| 1 | EXISTACT | Move: `CharacterPrl.cpp:2009, 2020`. Skill: `:2086, 2096` |
| 2 | MOVEPATH | Move: `CharacterPrl.cpp:2036, 2046`; `CharacterCmd.cpp:368, 528` (the last with type MOVE from `Cmd_BeginSkill`). Skill: `CharacterPrl.cpp:2116, 2126` |
| 3 | CANTMOVE | never sent |
| 4 | NOSKILL | Skill: `CharacterPrl.cpp:2146`; `CharacterCmd.cpp:496, 507` |
| 5 | NOOBJECT | Skill: `CharacterCmd.cpp:543` |
| 6 | ITEM_INEXIST | never sent |
| 7 | SKILL_NOTMATCH | Skill: `CharacterCmd.cpp:450` |

The original client ignores the type and calls `GetActor()->FailedAction()` (`PacketCmd_SC.cpp:1204-1213`,
`NetProtocol.cpp:2682-2694`).

**Our handling**

- `FailedActionNotice.Read` (`FailedActionNotice.cs:21-32`) and `FailedActionDecoder` (`FailedActionDecoder.cs:12-22`)
  make `ActionFailedEvent(worldId, actionType, (ActionFailureReason)reason)`.
- `ActionFailureReason` (`src/OpenPKO.Client.Messages/Play/Data/ActionFailureReason.cs`) names 0-5 and 7: NoSkill 4,
  NoTarget 5 (NOOBJECT) and SkillMismatch 7 come from SKILL. Value 6 is never sent and arrives as an unnamed enum
  value. 4, 5 and 7 come after a SKILL from `PlayerAttack` or from the `attack` step of `OpenPKO.Client.Cli`.
- The subscriber is `WorldScene.RecoverFromFailedAction` (`WorldScene.cs:87, 284-290`). For the own character it calls
  `PredictedMotion.RecoverFromFailedAction` (`PredictedMotion.cs:176-179`) for every type and reason. That calls
  `AbandonMove`: it snaps to the server position, ends a running attack and sends a pending move or attack again.

## PreMoveTime (536)

`CMD_MC_BASE + 36`. Server to client.

**Payload:** `u32 milliseconds`. The value is the GM `setping` value if one is set, else the last measured ping
(`Character.cpp:5470-5479`).

**To:** self.

**When sent:**

- On enter map (`CharacterCmd.cpp:296`)
- After each CheckPing reply (`CharacterPrl.cpp:266-290`). CheckPing goes out every `defPING_INTERVAL` = 20 s
  (`Character.h:26`, `CharacterRun.cpp:170-171`). See [session.md](session.md#checkping-537-server-to-client--checkpingreply-17-client-to-server).
- On the GM command `setping` (`CharacterSuperCmd.cpp:975-986`)

The server also adds the same ping to the first step of every move (`CharacterPrl.cpp:2055`, `MoveAble.cpp:509`). The
original client stores the value with `CWaitMoveState::SetPreMoveTime` and uses it as a pre-move distance
(`NetProtocol.cpp:1518-1521`, `STMove.cpp:886`).

**Our handling**

- `PreMoveTime.Read` (`PreMoveTime.cs:15-23`) and `PreMoveTimeDecoder` (`PreMoveTimeDecoder.cs:11-19`) make
  `PreMoveTimeChangedEvent(ms)`.
- The subscriber is `WorldScene.ChangePreMoveTime` (`WorldScene.cs:88, 292-298`). It sets `PredictedMotion.PreMoveTime`
  in seconds. The default is 0.5 (`PredictedMotion.cs:73`).
- The value is used only in `MeasurePathLengthGap` (`PredictedMotion.cs:349-352`): `max(10, speed × (2 + preMoveTime))`.
  This is the tolerance before the client snaps to the server path when it sends a move.
