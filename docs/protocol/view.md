# Map and view packets

See [README.md](README.md) for the file path conventions. The original server files are GBK-encoded, so some comments
show as unreadable text. The code reads clearly.

## Summary

1. **The client handles every EnterMap.** The first one comes to the character-select screen. Each later one goes to
   `WorldScene.SwitchMap`: map switches (portals, a ship that sails past a sea-map edge), teleports, relives, a map copy
   that closes, and the GM level change and transform. A switch on a ship makes the ship the main character again.
2. **The controlled character.** The last field of EnterMap, the `Ships` list, SeeType Switch and
   [CHANGE_CHA](actions.md#change_cha-17) move the control between the player's character and the own ship. A login at
   sea makes the ship from the `Ships` list, because the server sends no BeginSee of it.
3. **Kitbag readers find ship items with a fixed id list `{ 3988 }`** (`KitbagSlot.cs:9`). The server uses item type
   43 (`CharacterPacket.cpp:216`). Today 3988 "Vessel Deed" is the only type-43 item in
   `server/GameServer/resource/ItemInfo.txt`. Any other type-43 item makes the rest of the packet read
   wrong. This also goes against per-server content packs.
4. **The refused EnterMap branch never runs with this gate.** The gate disconnects and does not forward the packet
   (`ToGameServer.cpp:511-526`).

---

## EnterMap (516)

`CMD_MC_ENTERMAP` (`NetCommand.h:305`). Server to client.

**Reader:** `EnterMapReply.Read` (`src/OpenPKO.Legacy.Protocol/Messages/Play/EnterMapReply.cs:123-168`). Decoder
`EnterMapDecoder`, registered at `ServerConnection.Messages.cs:23`.

### Payload

| # | Field | Type | Notes |
|---|---|---|---|
| 1 | code | ushort | Not 0: we return `Refused(code)` and stop (`:142-145`) |
| 2 | isAutoLocked | byte | |
| 3 | isKitbagLocked | byte | |
| 4 | SwitchMap body | — | `SwitchMap.ReadBody` (`SwitchMap.cs:54-66`): enterType byte (0 Edge, 1 Carry), isNewCharacter byte, mapName string, canTeam byte |
| 5 | imps | int | |
| 6 | actor | [ActorCreate](#actorcreate) | The player's **main** (human) character, look type LOOK_SELF |
| 7 | defaultSkillId | short | |
| 8 | skillBagType | byte | The server writes `enumSYN_SKILLBAG_INIT` |
| 9 | skillBag | [SkillSlot](#skillslot) list | |
| 10 | serverTime | u32 | Starts the skill-state block |
| 11 | skillStates | [SkillState](#skillstate) list | |
| 12 | attributeType | byte | |
| 13 | attributes | [CharacterAttribute](#characterattribute) list | All ids 0-73 |
| 14 | kitbagType | byte | Read into `EnterMapReply.Kitbag`, a [KitbagSync](#kitbagsync) |
| 15 | kitbagCapacity | short | Only when kitbagType is 0 |
| 16 | kitbag | [KitbagSlot](#kitbagslot) list | |
| 17 | shortcuts | 36 × [ShortcutSlot](#shortcutslot) | |
| 18 | ships | byte count × [Ship](#ship) | `EnterMapReply.cs:204-215` |
| 19 | mainCharacterId | uint | The **controlled** character id (`pCCtrlCha->GetID()`) |

The server write order (`CharacterCmd.cpp:194-278`) matches field for field. The server also appends chLogin, player
count and player address (`:282-284`). The gate strips them (`ToGameServer.cpp:529-540`).

- **Map name:** the packet carries the `l_map` argument (`:212`). For a new character, the map that loads comes from a
  random birth point (`:84-90`), so the two names can differ.
- **Refused variant:** written at `CharacterCmd.cpp:305-312` and at `GameAppNet.cpp:512-519` (player creation fails).
  The gate `MC_ENTERMAP` sees retcode not 0 and calls `Disconnect(..., -33)`. The forward call is commented out
  (`ToGameServer.cpp:511-526`). **The client never receives this variant.**

### When the server sends it

The gate forwards every EnterMap through `ToGameServer::MC_ENTERMAP` (`:489`). `chLogin` sets the enter type: 0 gives
Carry (default, `:32`), not 0 gives Edge (`:116`). The default `chLogin` is 1 (`Character.h:167`).

| Situation | Path | enterType | Other values |
|---|---|---|---|
| First login (character select to world) | Gate `ToClient.cpp:1058` `EnterMap(...,0,...)`, then `GameAppNet.cpp:535` `Cmd_EnterMap(chLogin=0)` | **Carry (1)** | isNewCharacter = 1 when LV is 0 (`CharacterCmd.cpp:50-52`). If the player logged out on a ship, `BoatEnterMap` runs (`:60-75`) and mainCharacterId is the ship |
| Map switch to another map (same or other game server) | `SwitchMap` different-map branch sends `CMD_MT_SWITCHMAP` (`Character.cpp:441`). Gate `MT_SWITCHMAP` (`ToGameServer.cpp:413-465`) sends `EnterMap(...,1,...)` | **Edge (0)** | Before it, `GoOut` on the old map (`Character.cpp:363`) sends EndSee |
| Teleport on the same map | `SwitchMap` same-map player branch calls `Cmd_EnterMap` with chLogin 1 (`Character.cpp:390`) | Edge | |
| Target map not reachable, not a death switch | Gate sends `CMD_MC_SYSINFO` and re-enters the **source** map (`ToGameServer.cpp:451-462`) | Edge | Map name is the source map |
| Target map not reachable, death switch | Gate disconnects (`:463-466`) | — | No packet |
| Relive at origin | `OnDie` runs `GoOut` (`Character.cpp:1521`), then `SwitchMap` on the same map (`:1532`) | Edge | |
| Relive in city or on the relive map | `OnDie` calls `BackToCity(true)` (`:1491, 1504, 1542`). `BackToCity` (`:1906`) runs `GoOut` and `SetToMainCha`, then `SwitchMap` (`:1928`) | Edge | Cross-server: die flag 1 (`:451`) |
| Map copy closes | `SubMap::ClearPlayerCha` / `ClearAllCha`, then `BackToCityEx` (`SubMap.cpp:1586-1589, 1718-1721`, `Character.cpp:1930-1948`) | Edge | |
| GM level set, transform | `lua_SetGmLv` (`CharScript.cpp:5835`), `lua_TransformCha` (`:5971`): `Cmd_EnterMap(...,0)` | **Carry** | Sent while the character is in the world, with no `GoOut` before it |

Callers of `SwitchMap`: the map portal event `ExecuteEvent` (`Character.cpp:4801`); a ship that sails past a sea-map
edge, `AfterStepMove` (`:1617`); `MoveCity` (`:1832`, called by `lua_MoveCity` `NpcScript.cpp:508` and
`ProcessTeamMsg` `GameAppNet.cpp:1196`); NPC script `lua_MoveTo` (`NpcScript.cpp:469`); GM command
(`CharacterSuperCmd.cpp:100`); GM summon and goto (`GameAppNet.cpp:1669, 1713`).

### Our handling

`EnterMapDecoder.Decode` (`src/OpenPKO.Client.LegacyBridge/Play/EnterMapDecoder.cs:19-27`):

- **Refused:** `BeginPlayFailedEvent`. Only `CharacterSelectScreen` subscribes (`CharacterSelectScreen.cs:168`, handler
  `:513`). This never runs with this gate.
- **Success:** `MapEnteredEvent(MapName, (EnterType)EnterType, CharacterStateMapper.ToCharacterState(Actor, Attributes),
  Bag, IsBagLocked, Equipment, Ships, MainCharacterId)`. `Ships` is `ToCharacterState(ship.Actor, ship.Attributes)` for
  each ship. `IsBagLocked` is `IsKitbagLocked`, the start state of the Inventory lock (see
  [KitbagLock](items.md#kitbaglock-31--kitbagunlock-32--lock-state-553)). `Bag` is `BagSyncMapper.ToBagSync(Kitbag)` (see
  [KITBAG](actions.md#kitbag-6-kitbagtmp-28-bank-26-guildbank-30)). `Equipment` is
  `EquipmentMapper.ToEquipment(Actor.Look)`: the 34 look links as `BagItem`s, with the 9999 and 9998 link markers as
  `null` (see [LOOK](actions.md#look-5)). `WorldScene.Setup` makes the `CharacterInventory` from the event, so the
  Inventory's equipment slots start from the actor's look.
  1. The only subscriber is `CharacterSelectScreen.CompleteBeginPlay` (`:167`, `:499-511`). It pauses the drain,
     stores `EnteredMap` and emits `MapEntered`.
  2. `CharacterSelectScene.GoToWorld` (`CharacterSelectScene.cs:216-224`) calls `router.GoToWorld(new WorldPayload(entered))`.
  3. `WorldScene.EnterMap` shows the loading screen only for Carry. `LoadMap` loads the map by name, and
     `PlacePlayer` adds the player's character, keeps the own ships as data, and binds the movement, the camera and the pickers to
     the main character (`MainCharacterId`). Then it resumes the drain.
- **Every later EnterMap** goes to `WorldScene.SwitchMap`: it resets the world, then calls `PlacePlayer` on the same map
  or loads the new map first. After a sunk ship the map entry names the player's character, so the control goes back to it.
- **A switch on a ship** (sea-map edge, sea portal, GM `move`, Lua `MoveTo` / `MoveCity`) is a normal EnterMap with
  enter type Edge. `MainCharacterId` is the ship, and `PlacePlayer` binds it as at a login at sea. A switch to a
  different map gives the player and all ships new world ids. `ResetWorldState` removes all old characters, so only the
  ids of the new EnterMap stay. The ship stands at the packet position and does not move.

`CharacterStateMapper` (`CharacterStateMapper.cs:25-49`) keeps:

- WorldId, ControlType, TypeId (from `ActorCreate.CharacterId`, which is the server's `GetCat()`), Name, Position,
  Angle, ExistState (as `LifeState`), TeamLeaderId, guild id, name, motto and permission
- Level, HP, MaxHP, MP, MaxMP, Job, Exp, the two level thresholds, Gold, MoveSpeed, the attack time (ASPD), and the
  skill points TP and LIFETP (`CharacterState.SkillPoints`, `LifeSkillPoints`), the stat points AP
  (`StatPoints`), FAME, the rebirth level SAILLV and rebirth EXP CSAILEXP, and the final and base stats 25-46 and
  50-71 (`Stats`, `BaseStats`) (`ChangedAttributesMapper.cs`)
- the character look (hair, 34 item ids, fairy) or the ship look (BoatId, Header, Engine)
- the handle (`CharacterState.Handle`). A skill on the character sends it back
  ([SKILL](actions.md#skill-2)).

`EnterMapDecoder` puts defaultSkillId, skillBagType and skillBag in `MapEnteredEvent.SkillBag`, a
`SkillBagChangedEvent` with the world id of the character, as [SkillBagSync 510](skills.md#skillbagsync-510) gives.
The game client gives it to `SkillBag` and the default skill to `PlayerAttack.DefaultSkillId`. `OpenPKO.Client.Cli` reads
the default skill for the `attack` step (`PlayState.DefaultSkillId`).

`EnterMapDecoder` gives the 36 hotbar slots in index order as `MapEnteredEvent.HotbarSlots`
(`HotbarSlot(HotbarSlotType, gridId)`). `WorldScene.PlacePlayer` loads them into `Hotbar` after the skill
bag, at each EnterMap: a skill slot whose skill is not in the skill bag, or an item slot whose bag cell is empty,
shows empty, and the client sends [SHORTCUT](actions.md#shortcut-25) type 0 for it.

`EnterMapDecoder` gives the canTeam byte of the SwitchMap body as `MapEnteredEvent.CanParty`. Lua sets it for each
map with `MapCanTeam` (`server/GameServer/resource/teampk/ctrl.lua:11` gives 1,
`server/GameServer/resource/garner2/ctrl.lua:11` gives 0). `WorldScene.PlacePlayer` keeps it at each EnterMap, and the
player menu shows its party, duel and party fight entries only while it is on (see
[party.md](party.md#team-fight-ask-21)).

### Gaps

- Read and then dropped (each has a TODO): IsAutoLocked, Imps, IsNewCharacter, AttributeType, and of each ship the
  attribute type and the cargo kitbag.
- ServerTime and SkillStates go to `MapEnteredEvent.SkillStates`, the state list of the player character. The
  server time and the skill states of each ship go to `MapEnteredEvent.ShipSkillStates`, by ship world id (see
  [skill-states.md](skill-states.md#the-full-state-list)).
- Imps is the second amount of the original inventory form (`UIEquipForm.cpp:1626-1633`), which the design calls
  crystal. The inventory shows gold only for now. The original also updates the count from `CMD_MC_UPDATEIMP` 611
  (sent at `Character.cpp:7613` and `CharTrade.cpp:2117, 2122`; read at `NetIF.cpp:139`) and from the item-mall buy
  reply (`PacketCmd_SC.cpp:2754`).
- The kitbag sync type is always INIT here. The kitbag gaps are under
  [KITBAG](actions.md#kitbag-6-kitbagtmp-28-bank-26-guildbank-30).
- The mapper maps CommunityId and CommunityName (really the main character id and name) to `CharacterState.OwnerId`
  and `OwnerName`.
- The mapper drops all attributes except the 11 it maps. GmLevel goes to `CharacterState.GmLevel`. It also drops
  these actor fields: Motto, Icon, Radius, IsPlayer, EntityEvent, AppendLooks, and for ships BoatLook.PoseId,
  Body, Cannon and Equipment. Side goes to `CharacterState.Side`, Handle to `CharacterState.Handle`, PkControl to
  `CharacterState.PlayerKilling`, StallName to `CharacterState.StallName` (see [ActorCreate](#actorcreate) and
  [stall.md](stall.md#stall-name-859-and-the-stall-name-of-the-appear-packet)).
- The server writes the EnterMap actor before `pCMap->Enter` (`CharacterCmd.cpp:291`), and `SubMap::Add` sets the
  Map and Guild bits of the new map only then (`SubMap.cpp:378-383`). So these two bits are off in EnterMap. The bits
  of the new map come in a [PK_CTRL](actions.md#pk_ctrl-22) notice right after it (`CharacterCmd.cpp:293`).
- **Login at sea:** `WorldScene.PlaceLaunchedShip` makes the player's character from `Actor` and takes it out of the
  tree. Then it makes the ship in `Ships` that matches `MainCharacterId`, and the movement and the camera bind to the
  ship. The loading screen and the zone use the ship position.
  - The server sends no BeginSee of the own ship at a login at sea. The ship has a new world id at each login.
  - A main character id that is not the player and not an own ship logs a warning. Then the player's character is
    bound.
- The fixed ship item id list, and the `WriteBoat` count bug under [Ship](#ship).

---

## CharacterBeginSee (504)

`CMD_MC_CHABEGINSEE` (`NetCommand.h:277`). Server to client.

**Reader:** `CharacterBeginSee.Read` (`Messages/Play/CharacterBeginSee.cs:66-85`). Decoder
`CharacterBeginSeeDecoder`, registered at `ServerConnection.Messages.cs:27`.

### Payload

| # | Field | Type | Condition |
|---|---|---|---|
| 1 | seeType | byte | 0 New, 1 Switch |
| 2 | actor | [ActorCreate](#actorcreate) | Written with LOOK_OTHER |
| 3 | npcShow | [NpcShow](#npcshow-leaninfo-face) | Always present (0/0 for a non-NPC) |
| 4 | poseState | short | |
| 5 | lean | [LeanInfo](#npcshow-leaninfo-face) | Only when poseState is 1 |
| 6 | seat | [Face](#npcshow-leaninfo-face) | Only when poseState is 2 |
| 7 | attributeType | byte | INIT |
| 8 | attributes | [CharacterAttribute](#characterattribute) list | **Player:** all ids 0-73 (`FightAble.cpp:1228-1239`). **Monster or NPC:** 5 ids: LV, HP, MXHP, ASPD, MSPD (`FightAble.cpp:1211-1226`) |
| 9 | serverTime | u32 | |
| 10 | skillStates | [SkillState](#skillstate) list | |

Server writer: `CCharacter::OnBeginSeen` (`Character.cpp:507-588`).

- seeType is Switch when both characters belong to the same player (`:517-520`).
- An event entity puts its state in the top 4 bits of eventId (`:522-532`).
- On the "blind chaos" PK map (`g_Config.m_bBlindChaos`), the name, motto and guild strings are empty and the gear is
  replaced (`CharacterPacket.cpp:19-49, 339-418`). The layout does not change.

### When the server sends it

The server sends it only to the character that the player controls (`Character.cpp:468-474, 509-510`), and only if
`CanSeen` passes (`EyeshotCell.cpp:62-68`).

| Situation | Path | seeType |
|---|---|---|
| We enter a map (login, switch, relive, teleport). We see everyone in the 3×3 eyeshot cells | `SubMap::Enter` (`SubMap.cpp:754-766`), from `Cmd_EnterMap` (`CharacterCmd.cpp:291`), after EnterMap | New |
| Another character enters the map near us: monster or NPC spawn, monster respawn, a player who logs in or teleports, an event entity | `SubMap::ChaSpawn` (`SubMap.cpp:211`), `CNpcSpawn::Load` (`EntitySpawn.cpp:328`), `CEventEntity` (`EventEntity.cpp:63`), monster respawn through `COutMapCha::ExecTimeCha` step 2 and `SwitchMap` non-player branch (`SubMap.cpp:2097`, `Character.cpp:376-382`) | New |
| We or they move into a new eyeshot cell | `SubMap::MoveTo` (`SubMap.cpp:1459-1463`) | New |
| A hide or show state changes visibility (stealth) | `AddSkillState` / `DelSkillState`, `SubMap::RefreshEyeshot`, `EyeshotCell::RefreshEyeshot` (`Character.cpp:4559, 4565, 4688`; `EyeshotCell.cpp:132-157`) | New |
| A team member joins while one of us is hidden | `CGameApp::RefreshTeamEyeshot` (`GameAppNet.cpp:1239-1320`) | New |
| **We launch a ship.** We see our own ship | `BoatLaunch` (`Character.cpp:5733`), `BoatEnterMap` (`:5708`), `SkillPopBoat`, then `SubMap::Enter(ship)` (`FightAble.cpp:1624`) | **Switch** |
| **We dock.** We see our own human again | `BoatBerth` (`Character.cpp:5676`), `SkillOutBoat`, then `Enter(mainCha)` (`FightAble.cpp:1702`) | **Switch** |
| Other players see our ship launch or our dock | Same paths as the two rows above | New |

### Our handling

`CharacterBeginSeeDecoder` (`Play/CharacterBeginSeeDecoder.cs`) returns
`CharacterAppearedEvent(ToCharacterState(Actor, Attributes) with { NpcType = NpcShow.NpcType, QuestMark = NpcQuestMarkMapper.ToQuestMark(NpcShow.NpcState) }, (SeeType)SeeType, SceneEventMapper.ToSceneEvent(Actor.Event))`.
`NpcShow.NpcState` is the mission state of a talk NPC for the player who sees it (`CTalkNpc::MissionProc`,
`Character.cpp:537-545`). The bits and their quest mark are in [quests.md](quests.md#npc-state-change-825). The
head mark of the character shows the quest mark, or the GM mark when `Actor.GmLevel` is not 0.
`Actor.Side` goes to `CharacterState.Side` and `Actor.PkControl` to `CharacterState.PlayerKilling`. A seat block
(poseState 2) sets `CharacterState.IsResting` when its pose
is 16 (`RestPoseMapper.IsResting`) and replaces `CharacterState.Angle` with the seat angle. The server writes the
seat only for a character in Rest (`Character.cpp:566-570`), and it keeps the seat pose only for pose 16
(`CharacterPrl.cpp:2537-2555`). A lean block (poseState 1) with state 0 sets `CharacterState.Posture`: the pose
action, the angle, the anchor and the height in meters (`PostureMapper`). The server writes the lean for a character
whose last pose request was a [LEAN](actions.md#lean-16) (`Character.cpp:556-564`).

The subscriber is `WorldScene.AddSeenCharacter`:

- It ignores the event if the world is not ready.
- **Switch:** `AddSwitchedCharacter`. A character that the registry keeps out of the tree goes back into it at the new
  position, with the party leader id, side, guild and PK flags of the packet (`CharacterRegistry.Reattach`). For the
  player's character, every nameplate, the HUD and the Guild tab of the chat take the new state too. A character that
  the registry does not have (the ship at a launch) is made from the new actor data and kept as own ship data. Then
  `MainCharacterSwitch.Appear` completes a change notice that waits for this id.
- **New:** it ignores the player's character and the main character. Else it calls `CharacterRegistry.Remove(worldId)`, then
  `Add(state, player)`, which builds a model with a nameplate and a `ServerMotion`. A scene event on the character
  (a dock) adds a scene event spot (see [EntityEvent (345)](actions.md#entityevent-345)).
- A character with `IsResting` shows the last frame of action 16 (`seat`) at once (`Character._Ready`,
  `PlayMode.LastFrame`). The original starts a new `CInsertState` (`NetProtocol.cpp:2128-2137`), which plays the
  sit-down motion.
- A character with a `Posture` snaps onto the anchor, turns to the angle, uses the height in place of the terrain
  height and loops the pose action at once (`Character.TakePosture`).
- The minimap reads `NpcType` for the role tile of an NPC (type 0 and types above 15 show tile 10) and `Side` for
  the side colours of players in a side fight (`MapViewModel.PlaceMarkers`).
- The nameplate of a ship shows the guild, the owner name in the relation color, a durability bar and the ship name.
  The owner name is `CharacterState.OwnerName`.
- Events that arrive while the map loads wait in the queue: `PauseDrain` at `CharacterSelectScreen.cs:506`,
  `ResumeDrain` in `WorldScene.EnterMap`.

Server bytes of a switch BeginSee of a launched ship and of a docked player's character are pinned in
`tests/fixtures/packets/boat-switch-begin-see.hex` and `player-switch-begin-see.hex`, and of a dock in
`berth-begin-see.hex`.

### Gaps

- A switch BeginSee of a kept character changes its position, party leader id, side, guild and PK flags, and of a ship
  also the ship look. Its other look parts, attributes and life state stay as the last sync gave them. The original
  client also applies the new angle, handle, append look, name, motto, icon, stall name and GM level (`SetValue`,
  `NetProtocol.cpp:468-491`, and `CreateCha`, `:505-521`).
- The guild permission in the BeginSee of a ship is the field of the ship (`CharacterPacket.cpp:61`). The server sets
  that field only for the player's character, so the guild leader mark of a ship can be wrong.
- A sea login sends no BeginSee of the own ship. The client makes it from EnterMap.
- Read and dropped (each has a TODO): AttributeType.
- ServerTime and SkillStates go to `CharacterAppearedEvent.SkillStates` (see [skill-states.md](skill-states.md)).
- The same actor fields and attributes are dropped as in EnterMap, except the EntityEvent, which becomes the scene
  event. A monster sends no `Sp`, `MaxSp` or `Job`, so the
  mapper sets them to 0. ASPD is dropped.

---

## CharacterEndSee (505)

`CMD_MC_CHAENDSEE` (`NetCommand.h:278`). Server to client.

**Reader:** `CharacterEndSee.Read` (`Messages/Play/CharacterEndSee.cs:18-28`). Decoder `CharacterEndSeeDecoder`,
registered at `ServerConnection.Messages.cs:28`.

**Payload:** seeType byte (0 New, 1 Switch), worldId uint. There are no conditional fields.

Server writer: `CCharacter::OnEndSeen` (`Character.cpp:590-624`). seeType is Switch only when both characters belong
to the same player **and** the removed character's `ATTR_CHATYPE` is PLAYER (`:601-604`). The server also clears the
talk-NPC mission state for the viewer (`:609-618`).

### When the server sends it

The same control and `CanSeen` rules apply (`EyeshotCell.cpp:103-114`).

| Situation | Path | seeType |
|---|---|---|
| A character moves out of our eyeshot cells, or we move away from it | `SubMap::MoveTo` (`SubMap.cpp:1453-1457`) | New |
| **We leave the map.** We get EndSee for every character in view before the next EnterMap: map switch, teleport, relive, map copy clear | `SubMap::GoOut` (`SubMap.cpp:851-874`) from `SwitchMap` (`Character.cpp:363`), `OnDie` (`:1521`), `BackToCity` (`:1909`), `BackToCityEx` (`:1933`) | New |
| Another player near us leaves the map (switch, teleport, relive) | Same paths as the row above | New |
| A monster dies. After the wither time (default 10 s, `Entity.cpp:26`) it leaves the map. Later it respawns with BeginSee | `CCharacter::Die` queues it (`Character.cpp:1810`), then `COutMapCha::ExecTimeCha` step 1 runs `GoOut` (`SubMap.cpp:2062`) | New |
| A player dies | No EndSee. The body stays until relive, then `GoOut` sends EndSee as above | — |
| A character is freed: player logout or kick, summon lifetime ends, NPC deleted, GM kill | `CCharacter::Finally` runs `GoOut` (`Character.cpp:226`). Paths: `GoOutGame`, then `CPlayer::Finally` frees the main character and ships (`GameApp.cpp:1065-1083`, `Player.cpp:98-116`); `CharacterRun.cpp:46`; `Character.cpp:2253`; `CharacterSuperCmd.cpp:631, 647`. In offline mode (`m_bOfflineMode`) no EndSee is sent (`GameApp.cpp:1070-1073`) | New |
| We send EndPlay. We get one EndSee for each character in view before EndPlayReply | `TM_GOOUTMAP` from the gate `CM_ENDPLAY` | New |
| Summons and passengers are cleared | `CConjureMgr::FreeAll` / `CPassengerMgr::FreeAll` (`AttachManage.cpp:128, 280`) | New |
| A hide state starts, or a team member leaves while one of us is hidden | `EyeshotCell::RefreshEyeshot` (`EyeshotCell.cpp:150-152`), `RefreshTeamEyeshot` (`GameAppNet.cpp:1266-1272, 1311-1317`) | New |
| **We launch a ship.** Our own human leaves the map | `SkillInBoat`, then `GoOut(mainCha)` after `SetCtrlCha(ship)` (`FightAble.cpp:1646-1655`) | **Switch** to us, New to others |
| **We dock.** Our own ship leaves the map | `SkillPushBoat`, then `GoOut(ship)` (`FightAble.cpp:1736`), from `BoatBerth` (`Character.cpp:5699`) | **Switch** to us, New to others |

### Our handling

`CharacterEndSeeDecoder` (`Play/CharacterEndSeeDecoder.cs:19-21`) returns
`CharacterDisappearedEvent(WorldId, (SeeType)SeeType)`.

The subscriber is `WorldScene.RemoveCharacter`. If the world is not ready, it ignores the event.

- **Switch:** `MainCharacterSwitch.Disappear`. The registry takes the node and its nameplate out of the tree and keeps
  them (`CharacterRegistry.Detach`): no render, no `_Process`, and updates for its world id still change its state. A
  switch EndSee of the bound character waits until the change notice binds the other character.
- **New:** if the id is not the player's character and not the main character, `CharacterRegistry.Remove` frees the node and its
  `ServerMotion`, and the scene event spot of the character goes.
- A body that leaves the tree while it loads loads again when it comes back (`CharacterBody.ResumeLoading`).
- A character stops its effects (attached, item, refine and low HP) when it leaves the tree, and starts them again
  when it comes back (`Character._EnterTree`). So the player's effects do not show at sea and come back at the dock.

### Gaps

- A kept ship stays in the registry until the next map entry. A launch of a different ship makes a new node.
- The original client also closes an open booth and clears the target frame when the target leaves view
  (`PacketCmd_SC.cpp:606-620`). We have no booth or target UI yet. New UI must handle this.
- No field is skipped.

---

## SideInfo (542)

`CMD_MC_SIDE_INFO` (`CMD_MC_BASE + 42`). Server to client.

**Reader:** `SideInfo.Read` (`src/OpenPKO.Legacy.Protocol/Messages/Characters/SideInfo.cs`). Decoder `SideInfoDecoder`
(`src/OpenPKO.Client.LegacyBridge/Play/SideInfoDecoder.cs`).

**Payload:** worldId u32, side u8. Server writer: `CCharacter::SynSideInfo` (`Character.cpp:5493-5500`), with
`WriteSideInfo` (`CharacterPacket.cpp:96-99`). Original client: `SC_SynSideInfo` (`PacketCmd_SC.cpp:2596-2603`),
then `NetChaSideInfo` (`NetProtocol.cpp:2828-2834`).

**To:** eyeshot.

### When the server sends it

`CCharacter::SetSideID` (`Character.cpp:712-719`) sends it only when the side changes. Callers:

| Situation | Path | Character |
|---|---|---|
| A Lua script sets a side | `SetChaSideID` (`Expand.h:4502-4540`) | the character of the call. The repo scripts call it only for monsters: `guildwar01.lua` to `guildwar03.lua`, `secretgarden01.lua`, `secretgarden02.lua`, `forge.lua:4248-4372`, `ItemEffect.lua:3747-3775` |
| Launch a ship | `SkillPopBoat` (`FightAble.cpp:1622`): the ship takes the side of the player's character before it enters the map | the ship |
| Dock | `SkillOutBoat` (`FightAble.cpp:1697`): the player's character takes the side of the ship before it enters the map | the player's character |

The side is also in each [ActorCreate](#actorcreate) (field 22).

### Our handling

- `SideInfoDecoder` returns `SideChangedEvent(worldId, side)`.
- `WorldScene.ChangeSide` writes the game log line `side of <world id>: <side>`. It sets `CharacterState.Side` of the
  character in the registry (`Character.ChangeSide`). For the player's own character, every nameplate and character
  takes the new player state (`CharacterRegistry.ChangePlayer`).
- `CastCheck.CheckTarget` refuses a harmful skill and the default skill on a character with the side of the attacker,
  when that side is above 0, with message 164 (see [PK_CTRL](actions.md#pk_ctrl-22)).
- The minimap marker kinds read the side (`MapViewModel.PlaceMarkers`).

### Gaps

- A notice for a character that is not in view is dropped. The character gets its side from the next BeginSee.
- At a launch and a dock the side changes before the character enters the map. The notice goes to the eyeshot of the
  controlled character (`Entity.cpp:176-190`) before the BeginSee of the new character, so the client drops it. The
  side then comes in that BeginSee.

---

## CharacterEffectNotice (593)

`CMD_MC_CHAPLAYEFFECT` (`CMD_MC_BASE + 93`). Server to client.

**Reader:** `CharacterEffectNotice.Read` (`src/OpenPKO.Legacy.Protocol/Messages/Play/CharacterEffectNotice.cs`). Decoder
`CharacterEffectDecoder` (`src/OpenPKO.Client.LegacyBridge/Play/CharacterEffectDecoder.cs`).

**Payload:** worldId u32, effectId i32. Original client: `SC_ChaPlayEffect` (`PacketCmd_SC.cpp:3214-3222`), then
`NetChaPlayEffect` (`NetProtocol.cpp:3012-3020`), which calls `SelfEffect` with no dummy.

**To:** eyeshot.

### When the server sends it

| Situation | Path | Effect | Character |
|---|---|---|---|
| A script restores HP or SP | `ReAll`, `ReAllHp`, `ReHp`, `ReAllSp` and `ReSp` call `ReAllPlayEffect` (`CharScript.cpp:1955-2076`). The repo scripts call them as mission actions (`MisSdk/MissionSdk.lua:3724-3736`) | 114 | the character of the call |
| A script plays an effect | `ChaPlayEffect` (`NpcScript.cpp:1087-1110`), through the Lua `PlayEffect` (`MisSdk/NpcSdk.lua:886-888`): item scripts (`calculate/ItemEffect.lua`), forge scripts (`calculate/forge.lua:870-996`), NPC options (`MisSdk/NpcSdk.lua:1608`), the mission action `Starteffect` (`MisSdk/MissionSdk.lua:276`) and server addons | the id of the call: 345, 346 or 361 in the item, forge and NPC scripts | the character or the NPC of the call |

### Our handling

- `CharacterEffectDecoder` returns `CharacterEffectStartedEvent(worldId, effectId)`.
- `WorldScene.PlayCharacterEffect` plays the effect on the character in the registry (`Character.PlayEffect`), with no
  dummy. The effect record selects the dummy and the loop. An effect that is not in the effect table writes a warning
  to the log.

### Gaps

- A notice for a character that is not in view is dropped, as in the original client.
- The original client has a setting that hides effects, and it does not play the effects 574 to 577 on other players
  on the PK Silver map (`Character.cpp:890-901`). We have neither rule.

---

## ItemBeginSee (506)

`CMD_MC_ITEMBEGINSEE` (`NetCommand.h`). Server to client.

**Reader:** `ItemBeginSee.Read` (`Messages/Play/ItemBeginSee.cs:41-60`). Decoder `ItemBeginSeeDecoder`, registered at
`ServerConnection.Messages.cs:44`.

### Payload

| # | Field | Type | Notes |
|---|---|---|---|
| 1 | worldId | uint | |
| 2 | handle | int | The client sends it back in EVENT (18) |
| 3 | itemId | int | Item table id. 193 is a land portal, 2492 a sea portal |
| 4 | x | int | Centimetres |
| 5 | y | int | Centimetres |
| 6 | angle | short | |
| 7 | count | short | |
| 8 | appearType | byte | `EItemAppearType` (`CompCommand.h`): 0 monster loot or a resource, 1 throw, 2 natural. Only the first see has the spawn type, see below |
| 9 | sourceId | int | World id of the character that threw the item or of the monster or resource that dropped it. 0 for a portal |
| 10 | event | [EntityEvent](#entityevent) | Event id 0: the item has no scene event |

Server writer: `CItem::OnBeginSeen` (`Item.cpp:48-67`), sent to self.

`SubMap::ItemSpawn` (`SubMap.cpp:118-171`) sets the spawn type and the source, puts the item on the map (`Enter`, which
sends this packet to each player in view), then sets the spawn type to natural (`SubMap.cpp:156`). So only the
players in view at the spawn get the real type. A player who sees the item later gets natural, with the same source
id. The yaw is random: `rand() / 360` (`SubMap.cpp:146`).

### When the server sends it

The item comes into the eyeshot of the player: `CCharacter::OnBeginSee` (`Character.cpp:468-474`) from
`CEyeshotCell::EnterEyeshot` (`EyeshotCell.cpp:83`). This covers every item that is on the map when the player
enters it or walks near it, and every new item near the player.

| Situation | Path | event |
|---|---|---|
| **Static portal.** Every row of `<map>swhmap.txt` is an item with event id `lEventID` (1 land, 4 sea) when the map opens. Touch type range, exec type static map entry | `CMapSwitchEntitySpawn::Load` (`EntitySpawn.cpp:193-225`) from `SubMap.cpp:98` | portal, name empty |
| **Dynamic portal.** Lua `config_entry` sets the item (`SetMapEntryEntiID(entry, 2492, 4)`, `server/GameServer/resource/darkswamp/entry.lua`). Exec type dynamic map entry | `GameAppNet.cpp:1951-1970` | portal, name from `SetMapEntryEventName`, for example "Dark Swamp" |
| An item thrown by a player | `Cmd_ThrowItem` (`CharacterCmd.cpp:1581`), unequip to the ground (`:1175`), trade and bag overflow (`Character.cpp:3420, 3495, 3646`, `CharTrade.cpp:1677, 1767`) | none |
| Monster loot, from the Lua `Check_Baoliao` chances | `CFightAble::ItemCount` (`FightAble.cpp:2217, 2285`) from `EventCalculate.cpp:52, 171` | none |
| An item from a gathered resource (tree, ore, fish, wreck), from the Lua `Check_SpawnResource` | `CFightAble::SpawnResource` (`FightAble.cpp:2079`), type monster loot | none |
| GM `&make` to the ground | `CharacterSuperCmd.cpp:763` | none |

A captured static portal (the first row of `garnerswhmap.txt`):
`B00028C4 03000000 000000C1 0002B9B6 000409F8 E269 0001 02 00000000 B00028C4 02 0001 000100`. Pinned in
`ItemBeginSeeTests` and `ServerConnectionTests`.

**Confirmed live on 2026-11-17** (`GM2` and `GM1` in `OpenPKO.Client.Cli`, garner near (2230, 2598)):

- `GM2` killed a Mystic Shrub 75. Both players got the loot Shriveled Leaf 1573 with appear type 0 (monster loot), the
  source id of the shrub and count 1. The item packet came before the SKILL_TAR hit that killed the shrub.
- `GM1` went out of view and came back. It got the same item with appear type 2 (natural) and the same source id.
- `GM2` sent `&make 183,3,0,0`. `GM1` got the item with appear type 1 (throw), the world id of `GM2` as the source and
  count 3.

### Our handling

`ItemBeginSeeDecoder` (`Play/ItemBeginSeeDecoder.cs`) returns `GroundItemAppearedEvent(WorldId, Handle, ItemId,
Position in metres, Angle, Count, AppearType, SourceId, SceneEvent)`. `Angle` is the yaw in degrees.
`AppearType` is `GroundItemAppearType` (`Monster`, `Throw`, `Natural`), a cast of the byte. `SourceId` is the source
as a `uint` world id. `SceneEvent` is `null` for event id 0, else `SceneEvent(eventId & 0x0FFF, name)`. The
`OpenPKO.Client.Cli` event log shows all of these fields.

An item with no scene event goes to `GroundItemSpawner.Spawn` (`Features/GroundItems/GroundItemSpawner.cs`), with the
source character when it is in sight. The spawner skips an item that the item table does not have, or that has no
ground model (`groundModelPath`, from module column 0 of `iteminfo.txt`), with a warning, as the original does. A
`GroundItem` shows the ground model at the ground height of the position (0 at sea, `CSceneItem::_UpdatePos`), with
the yaw from the packet, and plays the ground effect of the item (the `ground` effect, `sAreaEffect`) in a loop while
it shows. How the item comes, as in `NetCreateItem` (`NetProtocol.cpp:1380-1414`):

| Appear type and source | What the item does |
|---|---|
| Monster, the source is alive and is not a resource | Hidden until the source starts to die (`Character.Die`, as `CReadyDieState::_Died` runs `ExecDied`) or leaves the tree, then flies |
| Monster from a resource (tree, ore, fish, wreck), or Throw | Flies at once |
| Natural, or no source in sight | Shows at once with no arc |

The arc copies `CArcTrack` (`arctrack.cpp`) with the values of `CMonsterItem::Exec` (`Actor.cpp:388-417`): speed
3.5 rad/s and height 5 m. It starts at the feet of the source. At the angle `a`, the height above the start is
`5 sin(a)` and the share of the horizontal path is `(1 - cos a) / 2`. The flight ends at a share of 0.9 (714 ms),
where the item moves to its ground point. The peak is at 449 ms.

The subscriber is `WorldScene.AddGroundItem` (`WorldScene.cs:1289-1313`). In the world, an item with a scene event
becomes a `SceneEventSpot` with its row of `tables/scene-events.json` (`SceneEventTable`, converted from
`objevent.txt`). `SceneEventRegistry.Add` places a `SceneEventMarker` with the event name, and:

- The born effect of the row (468 land portal, 494 sea portal), in a loop at the ground height of the position, until
  the marker goes. `stNetEvent::Exec` (`NetProtocol.cpp:2795-2817`) calls `CGameScene::CreateEffect`, which attaches
  the effect to no object, so the dummy of the effect row has no use here. Scene events on characters play theirs too.
- The ground model of the item, with its animation at double speed (`NetCreateItem`, `NetProtocol.cpp:1370`) and at sea
  level or higher. The original draws it for each scene event, with or without a born effect. The model of item 193
  (`zone`) is visible, and the model of item 2492 (`zone1`) is one point, so it shows nothing.

A scene event id that the table does not have logs a warning. How the player uses it: see
[EVENT (18)](actions.md#event-18).

### Gaps

- A ground item with a scene event, for example a portal, shows no item name. The pick up of a ground item is in
  [ITEM_PICK (8)](actions.md#item_pick-8).
- The top 4 bits of the event id (the entity state of an ENTITY type event, `Event.cpp:116`) are dropped. Portals
  are ACTION type events, where the original client reads no state.
- No field is dropped.
- `CMD_MC_EVENT_INFO` 541, which renames the event of an item in view (`MapEntry.cpp:44-53`), is not read. A dynamic
  portal that is renamed while in view keeps its old name.

---

## ItemEndSee (507)

`CMD_MC_ITEMENDSEE` (`NetCommand.h`). Server to client.

**Reader:** `ItemEndSee.Read` (`Messages/Play/ItemEndSee.cs:15-23`). Decoder `ItemEndSeeDecoder`, registered at
`ServerConnection.Messages.cs:40`.

**Payload:** worldId uint. Server writer: `CItem::OnEndSeen` (`Item.cpp:69-75`), sent to self.

### When the server sends it

`CCharacter::OnEndSee` (`Character.cpp:476-482`): the item leaves the eyeshot of the player. The player walks away,
leaves the map (`SubMap::GoOut` on a map switch, the same paths as [CharacterEndSee](#characterendsee-505)), or the
item leaves the map: it is picked up, its show time ends (`CItem::Run`, `Item.cpp:77-103`), or a dynamic portal closes
(`CDynMapEntryCell::FreeEnti`).

After a portal trigger, the server sends ItemEndSee for the portal before the EnterMap.

### Our handling

`ItemEndSeeDecoder` (`Play/ItemEndSeeDecoder.cs`) returns `GroundItemDisappearedEvent(WorldId)`. The subscriber
`WorldScene.RemoveGroundItem` (`WorldScene.cs:1315-1322`) calls `SceneEventRegistry.Remove` and
`GroundItemSpawner.Despawn`. A map switch also clears all markers and ground items (`WorldScene.ResetWorldState`).

### Gaps

- No field is skipped.

---

## Embedded blocks

### ActorCreate

`Messages/Characters/ActorCreate.cs:121-159`. Server writer: `CCharacter::WriteBaseInfo` (`CharacterPacket.cpp:12-89`).

| # | Field | Type | Notes |
|---|---|---|---|
| 1 | characterId | uint | Server `GetCat()`, the character type id |
| 2 | worldId | uint | |
| 3 | communityId | uint | Main character id, or its own id for a non-player |
| 4 | communityName | string | Main character name, or "" |
| 5 | gmLevel | byte | |
| 6 | handle | int | `CharacterState.Handle`. A skill on the character sends it back as `tarInfo2` |
| 7 | controlType | byte | `ATTR_CHATYPE` |
| 8 | name | string | |
| 9 | motto | string | |
| 10 | icon | short | |
| 11 | guildId | int | |
| 12 | guildName | string | |
| 13 | guildMotto | string | |
| 14 | guildPermission | int | |
| 15 | stallName | string | the stall name of a seller, empty with no stall |
| 16 | existState | short | |
| 17 | x, y | int, int | centimetres |
| 18 | radius | int | |
| 19 | angle | short | |
| 20 | teamLeaderId | uint | |
| 21 | isPlayer | byte | |
| 22 | side | byte | `CharacterState.Side`. Changes come in [SideInfo (542)](#sideinfo-542) |
| 23 | event | [EntityEvent](#entityevent) | |
| 24 | look | [LookInfo](#lookinfo) | |
| 25 | pkControl | byte | `CharacterState.PlayerKilling`. Changes come in [PK_CTRL](actions.md#pk_ctrl-22) |
| 26 | appendLooks | [AppendLook](#appendlook) | |

pkControl is the player killing flags of the character (`WritePKCtrl`, `CharacterPacket.cpp:91-94`): bit 0 Own (in
PK, the self switch), bit 1 Map (gymkhana, from `MapCanPK` of the map), bit 2 Guild (guild PK, map type 3). Bits 3-7
are not used, and `CharacterStateMapper.ToPlayerKilling` drops them.

### EntityEvent

`EntityEvent.cs:24-36`. entityId int, entityType byte (1 character, 2 item), eventId ushort (the top 4 bits carry the
event state for event entities), name string. Server: `Entity::WriteEventInfo` (`Entity.cpp:744-751`) and
`CEvent::WriteInfo` (`Event.h:53-57`).

### LookInfo

`LookInfo.cs:73-97`. syncType byte (0 full, 1 item data), typeId short, isBoat byte.

- isBoat is 1: [BoatLook](#boatlook) follows.
- Otherwise: hairId short, then 34 × [ItemGrid as a look link](#itemgrid-as-a-look-link).

Server: `WriteLookData` (`CharacterPacket.cpp:302-487`). isBoat is 1 only when `ATTR_CHATYPE == PLAYER && IsBoat()`.
A character with no look writes zero ids (`:305-322`), and our reader handles that. In EnterMap and BeginSee the sync
type is always full. The same block in NotiAction LOOK can have sync type 1: see
[actions.md](actions.md#look-5) for a length defect in that case.

### BoatLook

`BoatLook.cs:34-49`. Seven shorts: poseId, boatId, header, body, engine, cannon, equipment.

### ItemGrid as a look link

`ItemGrid.cs:107-148`. id short, dbId uint, needLevel short.

- id is 0: the grid stops here.
- syncType is 1: endure short, energy short, isValid byte, tradable byte, expiration int.
- Otherwise: count, endure ×2, energy ×2 (shorts), forgeLevel byte, isValid byte, tradable byte, expiration int, flag
  byte. If the flag is not 0: forge int, instanceId int, [ItemInstanceAttribute](#iteminstanceattribute).

This matches the server at `CharacterPacket.cpp:425-484`. In the blind-chaos branch, the flag is 0 for LOOK_OTHER
(`:391-395`).

The id is not always an item. The server writes 9999 (`enumEQUIP_BOTH_HAND`) into the other hand links of a
two-handed item, and 9998 (`enumEQUIP_TOTEM`) into the other links a body item takes (`CharacterCmd.cpp:870-884`,
`CompCommand.h:160-161`). The rest of the grid follows as for an item. The capture of `T1` on 2026-09-28 has 9999 in
link 6 while it holds a Newbie Sword (id 9) in link 9.

### ItemGrid as kitbag content

`ItemGrid.cs:192-227`. id short. id ≤ 0: the slot is empty. Otherwise: dbId, needLevel, the same state fields as the
look link, then **boatWorldId uint only if the id is in the ship item id list**, then forge int, instanceId int,
[ItemInstanceAttribute](#iteminstanceattribute).

Server: `WriteKitbag` (`CharacterPacket.cpp:168-231`). The server writes boatWorldId when the item **type** is 43
(`:216-223`). Our reader uses the fixed id list `{ 3988 }` (`KitbagSlot.cs:9`). See the summary.

### ItemInstanceAttribute

`ItemInstanceAttribute.cs:27-43`. A flag byte (read in `ItemGrid.cs:300-302`). If not 0: 5 × (id short, value short).
This matches `defITEM_INSTANCE_ATTR_NUM` = 5.

### KitbagSync

`KitbagSync.cs`. The `WriteKitbag` block (`CharacterPacket.cpp:168-233`): type byte, capacity short only when the type
is 0 (INIT), then the [KitbagSlot](#kitbagslot) list. EnterMap, [Ship](#ship), NotiAction KITBAG and KITBAGTMP, and the
[TemporaryKitbagSync](items.md#temporarykitbagsync-35--reply-554) reply all carry it.

### KitbagSlot

`KitbagSlot.cs`. Repeated (gridId short, content) until gridId < 0. The server ends the list with -1
(`CharacterPacket.cpp:230`).

### AppendLook

`AppendLook.cs:21-37`. 4 × (lookId short, then isValid byte only if lookId is not 0). Server: `WriteAppendLook`
(`CharacterPacket.cpp:489-509`), `defESPE_KBGRID_NUM` = 4.

### CharacterAttribute

`CharacterAttribute.cs:33-56`. count short, then count × (id byte, value). The value is uint for ids 15-24 and int for
others. The server writes every value as a 4-byte LONG (`FightAble.cpp:1192-1239`). See [attributes.md](attributes.md)
for the ids.

### SkillSlot

`SkillSlot.cs:69-143`. count short. count ≤ 0: the list is empty. Each entry: id short, state byte, level byte, useSp
short, useEndure short, useEnergy short, resumeTime int, rangeType short. If rangeType is not 0, 3 more shorts follow.

Server: `WriteSkillbag` (`CharacterPacket.cpp:101-166`). If a skill grid or its table data is missing, the server stops
writing early (`:148-153`), and the rest of the packet is wrong. This is a server bug.

### SkillState

`SkillState.cs:26-45`. The caller reads the serverTime u32. Then count byte, and count × (id byte, level byte, duration
int, startTick u32). Server: `WriteSkillState` (`FightAble.cpp:1170-1190`). See
[skill-states.md](skill-states.md#the-full-state-list).

### ShortcutSlot

`ShortcutSlot.cs:21-37`. 36 × (type byte, gridId short). Server: `WriteShortcut` (`CharacterPacket.cpp:511-518`).
`SHORT_CUT_NUM` = 3 × 12.

### Ship

`Messages/Play/Ship.cs:40-57`. [ActorCreate](#actorcreate), attributeType byte, [CharacterAttribute](#characterattribute)
list, [KitbagSync](#kitbagsync), serverTime u32,
[SkillState](#skillstate) list.

Server: `WriteItemChaBoat` (`CharacterPacket.cpp:538-545`). The order matches.

Server bug: `WriteBoat` (`:520-536`) writes `GetNumBoat()` as the count, but skips a null ship with `continue`. The
count then does not match the ships that follow, and our reader goes out of alignment.

### NpcShow, LeanInfo, Face

Used only by BeginSee. All three match `Character.cpp:543-573`.

- NpcShow (`NpcShow.cs:18-28`): showType byte, missionState byte.
- LeanInfo (`LeanInfo.cs:27-41`): state byte, pose int, angle int, x int, y int, height int.
- Face (`Face.cs:18-28`): angle short, pose short.
