# Craft packets

See [README.md](README.md) for the file path conventions. `forge.lua` is
`server/GameServer/resource/script/calculate/forge.lua`, `NpcScript01.lua` is
`server/GameServer/resource/script/MisScript/NpcScript01.lua` and `NpcSdk.lua` is
`server/GameServer/resource/script/MisSdk/NpcSdk.lua`.

## Summary

- This file covers the craft window of the four craft skills: the window open (600), the Start (80) and its run time
  (601), the Finish (81) and its result (602), and the unlock (29).
- The original calls the packets "life skill" (`CMD_*_LIFESKILL_*`) and the forms compose (Manufacturing), break
  (Analyze), found (Crafting) and cooking. The client messages (`src/OpenPKO.Client.Messages/Craft`) and the bridge
  (`src/OpenPKO.Client.LegacyBridge/Craft`) use the glossary words: craft skill, craft window. `CraftSkill` is the type.
  The window and its session are in `src/OpenPKO.Client/Features/Craft`.
- One flow for the four types: the talk to a craft NPC makes the server send 600 and add state 101 "Forging". The
  player fills the slots from the bag and presses Start (80). The server checks the slots and sends a run time (601).
  Run time 0 is a rejection: the server sends its reason as a system notice first. The window runs its mini-game for the
  run time. Stop, the game answer or the end of the time sends the Finish (81). The server checks the slots again,
  takes the materials, makes the product, syncs the bag and sends the result (602). The close sends the unlock (29),
  which takes state 101 away.
- The readers are pinned on bytes from the testing server (2026-12-10, Manufacturing at the Substance Generator):
  600, 601 with a run time and with run time 0, 602 with a product and 602 with -1. The Start that the server accepted
  is pinned as a writer test.
- The CLI step `craft` (`src/OpenPKO.Client.Cli/Features/Craft/Steps/CraftStep.cs`, see
  `docs/agents/client-cli.md`) runs one craft of each of the four types with these packets.
- Each type has its window (`CraftSkillDefinition`): the slots, the slot checks, the game and the kind of answer of
  its Finish.

| Type | Craft skill | NPC (talk function) | Bag slots (N) | Extra `i16` in 80 | Extra `i16` in 81 | Begin / check / end script |
|---|---|---|---|---|---|---|
| 0 | Manufacturing | Substance Generator (`b_talk27`) | 6: fairy, blueprint, tool, 3 materials | none | none | `begin_manufacture_item`, `can_manufacture_item`, `end_manufacture_item` |
| 1 | Analyze | Substance Analyzation Tool (`b_talk28`) | 4: fairy, tool, equipment, catalyst | none | none | `begin_manufacture3_item`, `can_fenjie_item`, `end_fenjie_item` |
| 2 | Crafting | Big Furnace (`b_talk26`) | 6 | 1 | the bet: 1 Big, 0 Small | `begin_manufacture1_item`, `can_manufacture_item`, `end_manufacture_item` |
| 3 | Cooking | Matchstick (`b_talk25`) | 6 | 0 | the percent of the run time | `begin_manufacture2_item`, `can_manufacture_item`, `end_manufacture_item` |

The bridge maps the craft skill to the type in `CraftSkillMapper`. The slot counts are `g_sLiveSkillNeedItemNum`
(`CharacterPrl.cpp:24`).

### Server state

- `lua_LifeSkillBegin` (`CharScript.cpp:5445-5492`) calls `ForgeAction()`, which adds state 101 "Forging". The client
  obeys its state restrictions, so the character stays in place while the window is open.
- `CPlayer::m_bInLiftSkill` ("a run is going") is set when the begin script gives a run time that is not 0
  (`CharacterCmd.cpp:3419`) and cleared by each Finish (`CharacterCmd.cpp:3280`, `3288`) and at login
  (`GameAppNet.cpp:526`). A Start while it is set gets only the notice "previous request not finished", with no 601.
- `CPlayer::m_strLifeSkillinfo` keeps the text that the begin script returned. The Finish reads the Manufacturing
  quality from it (`CharacterPrl.cpp:990-994`) and 602 sends it back. A login clears it (`GameAppNet.cpp:525`).
- The server does not check the run time and does not check that a run is going at the Finish: a Finish with no run
  runs the check and the end script, and crafts.

---

## Craft window open (600)

**Type**

- S→C from the game server, 600 `CMD_MC_LIFESKILL_BGING` (the same value as `CMD_CM_ITEM_UNLOCK_ASR` in the other
  direction; the two do not clash). Reader: `BeginLifeSkillNotice` (`Messages/LifeSkill/BeginLifeSkillNotice.cs`)
  through `CraftOpenDecoder` (`src/OpenPKO.Client.LegacyBridge/Craft/CraftOpenDecoder.cs`).

**Payload**

- `i32` type (0 to 3).

**Server**

- `lua_LifeSkillBegin` (`CharScript.cpp:5445-5492`) is the only writer. It goes to self. The NPC script calls it
  through a popup item (`NpcSdk.lua:1553-1554`): the talk functions `b_talk25` to `b_talk28`
  (`NpcScript01.lua:9205-9221`) call `Popup(LifeSkillBegin, type)`, so the first talk to the NPC opens the window with
  no dialog page. Shaitan City has the Matchstick and the Substance Generator (`magicsea/magicseanpc.txt` rows 85 and
  86); `garnernpc.txt` and `darkbluenpc.txt` have the others.
- With no NPC in view, a bag password lock or a book read, the server sends no 600 (the last two with a notice).

**Client**

- `CraftOpenDecoder` returns `CraftWindowOpenedEvent(skill)`, or `null` for a type that is not 0 to 3.
- `WorldScene.OpenCraft` closes an open craft window (with its unlock), the Blacksmith window and the NPC dialog, and
  opens `CraftSession` with the NPC of the last talk request (`_talkedNpcId`, set when the client sends
  `OpenNpcDialogCommand` or a dialog command). The original keeps the NPC of its talk form, which is stale for a popup
  NPC. A craft skill with no `CraftSkillDefinition` (none today) would get the unlock at once and a warning in the log.
- `HudScreen.OpenCraft` ends the repair state, closes the NPC shop, the sea trade and the black market windows, opens
  the bag window and opens `CraftWindow` at the left of the bag window.

**Gaps**

- A 600 while the player is not standing in the world (map load) is dropped, and state 101 stays until the next close
  of a craft window or login.

---

## Craft start (80) and craft finish (81)

**Type**

- C→S to the game server, 80 `CMD_CM_LIFESKILL_ASR` (Start) and 81 `CMD_CM_LIFESKILL_ASK` (Finish). Writer:
  `LifeSkillItemRequest` (`Messages/LifeSkill/LifeSkillItemRequest.cs`) through `CraftItemsEncoder` for
  `StartCraftCommand` and `FinishCraftCommand`.

**Payload**

- `i32` type, `u32` NPC id, then one `i16` bag slot for each slot of the type (-1 for an empty slot), then the extra
  `i16` of the table above.
- The Start of Crafting sends 1 and the Start of Cooking sends 0, as the original (`CS_Found`, `CS_Cooking`,
  `PacketCmd_CS.cpp:1276-1316`). `CraftItemsEncoder` writes these, from `CraftRequestLayout`. The Finish carries the
  game answer of the session.
- The original writes the NPC id of its talk form (`g_stUINpcTalk.GetNpcId()`), the client writes the NPC of the
  window.

**Server**

- **Start** (`CharacterPrl.cpp:1037-1080`): the server reads the type (a type that is not 0 to 3 is dropped), the NPC
  id (not used) and the slots. Its switch has no `break` after case 0 and case 1 (server defect): type 0 reads a
  string, then a short, past the end of the packet; type 1 reads a short past the end. The read past the end gives an
  empty string and 0. Then `Cmd_LifeSkillItemAsR` (`CharacterCmd.cpp:3304-3437`):
  - A bag password lock, a book read, a run that is going ("previous request not finished"), and a stall or a trade
    send a notice and no 601.
  - The begin script runs the check script (`can_manufacture_item_main`, `forge.lua:2714-2896`, for types 0, 2 and 3).
    A rejection sends its notice, for example "Fairy skill level do not match tool level", "Please use tool",
    "Lack of quantity for certain required item" or "Not enough Fairy Coins in backpack.", and gives run time 0.
  - Otherwise it gives the run time and its text, for Manufacturing the quality 1 to 11 (`forge.lua:2912-2994`).
- **Finish** (`CharacterPrl.cpp:979-1036`): the server reads the type, the NPC id and the slots, and the extra short
  of types 2 and 3. For type 0 the answer is the quality that the begin script gave. `Cmd_LifeSkillItemAsk`
  (`CharacterCmd.cpp:3186-3301`): a bag password lock or a book read sends a notice and no 602. A stall or a trade,
  and a check script that rejects, send their notice and 602 with -1. Otherwise the end script takes the materials
  and the Fairy Coins, makes the product, changes the blueprint uses and the tool, and gives the bag slot of the
  product or -1 (`end_manufacture_item`, `forge.lua:3172-3418`). The bag sync (types 11 or 12, `SynKitbagNew`) comes
  before 602.

**Client**

- Start: the Start button of the craft window (`WorldScene.StartCraft`, `CraftSession.Start`), and the repeat count
  after a success (`CraftSession.ReceiveResult`). The session sends the slots of the window in the definition order.
- Finish: Stop (`CraftSession.Stop`), the end of the run time (`CraftSession.TickRun`), and a close trigger during
  a run (`CraftSession.CloseByTrigger`), which ends the run as the end of the time does before it sends the unlock.
  Manufacturing and Analyze send no answer. Cooking: Stop sends the percent of the run time that passed, cut to a
  whole number, and the end of the time sends 100 (`UICookingForm.cpp:308-338`). Crafting has no Stop: Big sends 1,
  Small sends 0, and the end of the time sends a random 0 or 1 (`UIFoundForm.cpp:406-442`,
  `CraftSession.Bet`). The slot count, the kind of answer and the Start answer of each craft skill are in
  `CraftRequestLayout` (`src/OpenPKO.Client.Messages/Craft/Data`), which the session, the encoder and the CLI step read.
- The window rejects a close from the Start to its 601, as the original does (`bLock`, `UIComposeForm.cpp:410`), so
  that the server never keeps a run that the window forgot. The Start of a repeat count is the same.

**Gaps**

- A Start that the server rejects with no 601 (bag password lock, book read, a run that is going, stall or trade,
  a missing begin script) sends a system notice in the same handler and nothing else (`CharacterCmd.cpp:3306-3380`).
  The window takes a system notice that comes while it waits for the run time as that rejection: it goes back to the
  fill stage with the slots kept and the repeat count back to 1 (`CraftSession.ReceiveNotice`). Any other notice in
  that wait does the same. A begin script error (`lua_pcall` fails, `CharacterCmd.cpp:3397-3404`) sends nothing: the
  window waits until a close trigger, as the original does.
- The server needs no run to accept a Finish. The client sends a Finish only during a run.

---

## Craft run (601)

**Type**

- S→C from the game server, 601 `CMD_MC_LIFESKILL_ASR`. Reader: `LifeSkillAnswerNotice`
  (`Messages/LifeSkill/LifeSkillAnswerNotice.cs`) through `CraftRunDecoder`.

**Payload**

- `i32` type, `i16` run time in seconds, string text. The text is empty for types 0, 2 and 3. For type 1 it is the
  first part of the begin script text, the target number (`CharacterCmd.cpp:3427-3430`).
- Captured: `00000000 000A 0001 00` (Manufacturing, 10 s) and `00000000 0000 0001 00` (rejection).

**Server**

- `Cmd_LifeSkillItemAsR` (`CharacterCmd.cpp:3422-3435`) is the only writer. It goes to self, after each Start that
  passes the first checks (see the Start).

**Client**

- `CraftRunDecoder` returns `CraftRunStartedEvent(skill, run time, text)` for a run time above 0, and
  `CraftRunRejectedEvent(skill)` for 0 or less. `null` for an unknown type.
- `CraftSession.ReceiveRun` starts the run: the bar runs for the run time, the Manufacturing quality text rolls, the
  close button and Esc do nothing and the slots are locked. The Analyze game shows the text, the target number, on the
  left. `CraftSession.ReceiveRejection` gives the window back to the
  fill stage with the slots kept and the repeat count back to 1. The notice of the rejection shows in the System
  channel of the chat, as each system notice does.

**Gaps**

- The session keeps the last Start that has no 601 yet. A 601 with a run time for it that comes when the window no
  longer waits (after the notice of the wait, after a close trigger, or under a new craft window) gets its Finish at
  once (`CraftSession.ReceiveRun`), with the bag slots of that Start and the answer of the end of the time. The
  server then clears its run and sends 602, which the window drops. The close trigger sent the unlock already; a
  close under a new window sends none. A 601 with run time 0 for it only ends the wait. A disconnect forgets it: the
  server clears the run at the next login.

---

## Craft result (602)

**Type**

- S→C from the game server, 602 `CMD_MC_LIFESKILL_ASK`. Reader: `LifeSkillAskNotice`
  (`Messages/LifeSkill/LifeSkillAskNotice.cs`) through `CraftResultDecoder`.

**Payload**

- `i32` type, `i16` result, string text. The result is the return value of the end script, or -1 for a fail. For
  types 0, 2 and 3 (`end_manufacture_item`) it is the bag slot of the product. For Analyze (`end_fenjie_item`,
  `forge.lua:3532-3625`) it is 1: the reward goes into the bag with no bag slot in the reply. The text is the
  quality "1" to "11" (Manufacturing), "d1,d2,d3" (Crafting), the second part of the begin script text, the server
  number (Analyze, `CharacterCmd.cpp:3292-3297`), or the Cooking value. After a login with no run, the text is empty.
- Captured: `00000000 001B 0003 313100` (product in bag slot 27, quality 11) and `00000000 FFFF 0001 00` (a Finish
  that the check rejected after a login: -1 and no quality).

**Server**

- `Cmd_LifeSkillItemAsk` (`CharacterCmd.cpp:3287-3300`) is the only writer. It goes to self after each Finish that
  passes the bag password and book checks.

**Client**

- `CraftResultDecoder` returns `CraftFinishedEvent(skill, product bag slot, text)`: a result below 0 is no product.
- `CraftSession.ReceiveResult` gives a `CraftResult`: a result of 0 or more is a success. Only a craft skill with a
  product slot (not Analyze) reads the result as a bag slot. It shows the product in the product slot until the next
  run time, and puts back the inputs
  that are still in their bag slots and still pass the slot check. With no blueprint, or a blueprint with no uses
  left, all slots stay empty. After a success with runs left on the repeat count, it counts down and sends the next
  Start with the same slots. A fail or the last run sets the count back to 1.
- The Manufacturing game shows the quality word of the text (`ManufacturingQuality`): quality 1 and anything that is not 1
  to 11 (quality 0, an empty text) show "Failed". The original reads outside its word list for quality 0, and its fail word
  is "Thankyou".
- The Crafting game shows the dice of the text "d1,d2,d3" (1 to 6 each) and their sum, as the design of #453 shows
  it. The server rule for the bet (`CharacterPrl.cpp:1010-1026`): a sum of 10 or more is Big. A text that is not
  three dice from 1 to 6 keeps the dice as they are. The Analyze game shows the text, the server number, on the right.
  The Cooking game shows no text.
- **The original client** puts the product in its product slot only for a result above 0
  (`UIComposeForm.cpp:77`), so a product in bag slot 0 does not show. The client shows it. The original reads the die
  numbers with no range check (`UIFoundForm.cpp:59-70`).

**Gaps**

- The Cooking value of the text is not shown, as in the original.

---

## Unlock (29)

**Type**

- C→S to the game server, 29 `CMD_CM_ITEM_FORGE_CANACTION`. Writer: `ItemForgeCanActionRequest`
  (`Messages/Forge/ItemForgeCanActionRequest.cs`) through `UnlockCraftEncoder` for `UnlockCraftCommand`.

**Payload**

- `i16` 0, as the original (`CS_UnlockCharacter`, `PacketCmd_CS.cpp:1318-1323`). The server reads `u8`
  (`CharacterPrl.cpp:909-915`), the high byte of the short, so a short 1 would still read as 0.

**Server**

- The server removes state 101 for 0 (`ForgeAction(false)`) and adds it for any other value. It sends no reply.

**Client**

- `CraftSession.Close` (close button, Esc) and `CraftSession.CloseByTrigger` send it when the connection is up. The
  close triggers are the triggers of the Blacksmith window (map change or teleport, main character switch, trade
  start, the close talk (803) of the craft NPC, another NPC window, a walk out of the NPC range) and the death of the
  main character. A disconnect closes the window with no packet (`CraftSession.Discard`). From the Start to its
  601, and during a run, the close button and Esc do nothing, as in the original (`bLock`).
- A new craft window (600) or a Blacksmith window (`BeginItemForge` and the other forge opens) over the craft window
  closes it with `CraftSession.CloseWithoutUnlock`: the server set state 101 for the new window, and an unlock would
  free the character while the new window is open. A run that is going still gets its Finish. The new craft window
  closes the Blacksmith window with no cancel for the same reason.
