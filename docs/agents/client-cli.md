# OpenPKO.Client.Cli

`OpenPKO.Client.Cli` is a scripted second player. It sends the same typed commands as the game client. It has two
modes, which run the same steps:

- File mode runs a scenario file and exits.
- Live mode takes one step at a time over HTTP on `localhost`. See [Live mode](#live-mode).

```sh
dotnet run --project src/OpenPKO.Client.Cli -- --server <host>:<port> --account <name> --password <text> --scenario <file>
dotnet run --project src/OpenPKO.Client.Cli -- --server <host>:<port> --account <name> --password <text> --live [--port <port>]
```

`--say-interval <seconds>` is optional: the server's minimum time between two chat lines, 1 s when not given. Keep
scenario files next to their ticket under `.scratch/`. GM commands are in `gm-commands.md`.

A scenario has one step on each line. Empty lines and lines that start with `#` are skipped. Positions are in meters
and times are in seconds. A `[timeout]` must be more than 0. A step with no `[timeout]` waits 30 seconds at most.

| Step                               | Action                                                                        |
|------------------------------------|-------------------------------------------------------------------------------|
| `play <character>`                 | log in, select the character by name and enter the world                      |
| `move <x> <z> [timeout]`           | walk to the point and wait until the move ends. A block or a refusal fails it |
| `teleport <x> <z> <map> [timeout]` | send `&move <x>,<z>,<map>` and wait for the map entry. GM only, whole meters  |
| `stop`                             | ask the server to end the current move or fight, as a ground click does during an action. Does not wait |
| `wait-actor <name> [timeout]`      | wait until the actor is in sight. Ends at once when it is already in sight    |
| `wait-event <EventName> [timeout]` | wait for a server event by its type name, such as `PartyInvitedEvent`         |
| `wait-packet <opcode> [timeout]`   | wait for a server packet by its decimal opcode, such as `5030`, and show its bytes in hex |
| `sleep <seconds>`                  | wait a fixed time. `sleep 0` is permitted                                     |
| `accept`, `decline`                | answer the newest open invite: a party invite, a fight invite or a trade request |
| `invite <name>`                    | invite the character with that name to the party                              |
| `leave`                            | leave the party. Fails when the character is in no party                      |
| `kick <name>`                      | kick the party member with that name. Fails when another member leads         |
| `say <text...>`                    | say the rest of the line in local chat, also a GM command                     |
| `say-party <text...>`, `say-guild <text...>`, `say-world <text...>`, `say-trade <text...>` | say the rest of the line in Party, Guild, World or Trade chat |
| `pm <name> <text...>`              | say the rest of the line to the player with that name in a private message    |
| `use <bag slot> [timeout]`         | use or equip the item in the bag slot. Bag slots start at 0                   |
| `attack <name> [timeout]`          | attack the nearest living actor of that name and wait for its death           |
| `cast <skill id> <character name \| self \| x,y> [timeout]` | cast the skill and wait for its SKILL_SRC (`CharacterCastEvent`) |
| `gather <resource name> [timeout]` | gather from the nearest living resource of that name until the gather stops |
| `craft <skill> <npc id \| name> <bag slots> <stop seconds \| big \| small> [timeout]` | talk to the craft NPC, start the craft with the bag slots, answer the game and wait for the result |
| `wait-hit <name> [timeout]`        | wait for a hit on an actor with that name, also on the own character          |
| `pick-up <item name> [timeout]`    | walk to the nearest ground item of that name when it is more than 7 m away, pick it up and wait for the bag change |
| `pick-up-all`                      | send a pick for each ground item with no scene event in 7 m. Does not wait    |
| `fight <duel\|party> <name>`        | ask the nearest living player of that name in sight to a duel or a party fight. Does not wait |
| `trade <name>`                     | ask the nearest living player of that name in sight to trade. Does not wait   |
| `cancel-trade`                     | cancel the open trade, as Esc does in the game client. Does not wait          |
| `trade-put <bag slot> <trade slot> <count>` | put the count of the bag item in the trade slot. Does not wait                |
| `trade-take <trade slot>`          | take the own item of the trade slot back to the bag. Does not wait            |
| `trade-gold <gold>`                | set the gold of the own side of the trade. Does not wait                      |
| `lock-trade`, `confirm-trade`      | lock the own side, or confirm the trade. Do not wait                          |
| `guild-apply <guild id>`           | apply to the guild with that id. Does not wait                                |
| `guild-approve <name> [timeout]`   | ask for the applicant list (404), wait for it (904) and approve the applicant with that name |
| `guild-kick <name>`                | kick the guild member with that name. Fails on the own row and on the leader. Does not wait |
| `guild-permission <name> <bits> [timeout]` | set the permission bits of the guild member, such as `33` or `0x21`, and wait for the 5031 reply |
| `upgrade-skill <skill id> [timeout]` | ask for one more level of the skill and wait for the skill bag change       |
| `spend-stat-point <str\|agi\|con\|spr\|acc> [timeout]` | spend one stat point on the base stat and wait for the reassign sync |
| `wait-state <state id> <on\|off> [timeout]` | wait for a state list of the own character with (`on`) or without (`off`) the state |
| `stop-state <state id>`            | ask the server to remove the state from the own character (STOP_STATE). Does not wait |
| `set-hotbar-slot <index> <type> <grid id>` | put a skill or an item on a hotbar slot. The server sends no reply    |
| `quit`                             | close the connection and end the run                                          |

Rules:

- Events
  - `wait-event` takes the first matching event that arrived after the event of the previous `wait-event`, or after
    the start of `play`. An event that arrived during an earlier step counts. An event from before the previous wait
    does not count. The client keeps the newest 10,000 events. The result shows the event with its values, for
    example `PartyInvitedEvent { InviterId = 7, InviterName = "T1" } arrived`.
  - `move`, `teleport` and `use` wait for the reply to what they send. An event of the same type from before the
    step does not count. So after a step that causes the same event, wait for that event first: for example, put
    `wait-event BagChangedEvent` between a `&make` and a `use`.
  - `accept` and `decline` answer the newest open invite, a party invite (`PartyInvitedEvent`), a fight invite
    (`FightInvitedEvent`) or a trade request (`TradeRequestedEvent`). They use up that invite and all older invites
    of all kinds. A party invite ends when the server cancels it. A fight invite and a trade request stay open until a
    step answers them, a newer invite comes, or the client logs in again. `decline` of a trade request sends nothing,
    as the game client does.
  - `wait-packet` takes the first server packet with the opcode after the packet of the previous `wait-packet`, in the
    same way. It does not see the packets that the client sends. The client keeps the newest 10,000 packets, also
    from an earlier login.
- Guild
  - `guild-kick` and `guild-permission` find the member by name in the member list of the last 5030 start, with the
    5030 changes after it. The group server sends the list at the first map entry. A 5030 stop clears the list.
- Steps that do not wait
  - `invite` and `say` send and do not wait. The server tells about a refusal only with a system message, which arrives
    as `SystemMessageReceivedEvent` with the text. To know the result, wait for an event: `PartyChangedEvent` when the other
    player accepts.
  - The server drops a chat line that comes less than its `say_interval` after the last line, GM commands too. So
    `say` waits until `--say-interval` and 0.1 s more have passed since the last `say`.
  - `say` writes each `#21` as `#99`, because the gate drops a Local message that holds `#21`. Each Local message of a
    character in view, the own message too, arrives as `LocalMessageReceivedEvent` with the world id of the speaker
    and the text, with each `#99` read as `#21`. A text of `***0` to `***50` arrives as `MoodShownEvent`, not as a
    message.
  - `say-party`, `say-guild`, `say-world` and `say-trade` send the text as typed, with no `#21` rule and no prefix,
    and do not wait. The say interval applies to `say` only. The group server refuses a second World message in 60 s
    and a second Trade message in 300 s with the system message "Do not spam!", charges gold for a World message of a
    player who is not a GM, and drops a Party message with no party with no reply.
  - A Party message arrives as `PartyMessageReceivedEvent` with the character id of the sender and the text. A Guild,
    World or Trade message arrives as `ChatMessageReceivedEvent` with the channel, the sender name and the text. The own
    message comes back too.
  - `pm` sends the text as typed, with no `#21` rule, and does not wait. The group server returns each private message
    to the sender and to the target as `PrivateMessageReceivedEvent` with the sender name, the target name and the
    text. It refuses a private message to a player who is not online with the system message "[<name>] is not online",
    and a second private message in 1 s with "Do not spam!". It drops a name of more than 16 bytes with no reply.
  - A system message (517) and a guild notice (5417) arrive as `SystemMessageReceivedEvent`, a screen notice (860) as
    `ScreenNoticeReceivedEvent`. Each has the text.
  - A broadcast (5400) arrives as `BroadcastReceivedEvent` with the text, a scroll text (5411) as
    `ScrollTextReceivedEvent` with the text and the count, and a popup notice (568) as `PopupNoticeReceivedEvent` with
    the text. The GM commands `/shout <text>` and `&scroll <text>` send the first two to each player in the world.
- Server facts
  - On 2026-10-03 the test server ignored an `invite` sent at once after `play`, with no reply. Put `sleep 3` between
    them.
  - The server sends no reply to a consumable used less than 200 ms after any other consumable on the server. `use`
    then fails at its time limit.
- Combat
  - `attack` sends one skill action with a path from the own position to the actor, as the original client does
    when the actor is in range. The server walks into range and repeats the hit. The step does not send again, so a
    monster that runs out of range (fight stop TargetOut) fails it. Run `attack` again.
  - The skill is the default skill of the last map entry or skill bag sync.
  - `cast` sends one skill action and ends at the first SKILL_SRC of that skill, with its fight state in the result.
    A FailedAction or a walk that stops out of attack range fails it. The target picks the cast kind:
    - a monster, resource or building name: the nearest living actor of that name, its ids, and a path from the own
      position to it.
    - `self`: the own ids and a path of two equal points at the own position.
    - `x,y` in meters, with no space: a ground point, and a path from the own position to it. For an area skill with
      range 0, give the own position, as the `entered` or `moved` result shows it.
  - `gather` takes the skill from the kind of the resource: tree 200, ore 201, fish swarm 231, wreck 232. It sends
    one skill action. The server then casts the skill again after each cooldown until the gather stops. The step
    ends at the death of the resource, at a hit that does not change the HP of the resource, at a FailedAction
    and at a SKILL_SRC with a fail flag. After a hit with no HP change it sends a stop, because the server does
    not stop by itself. The result gives the stop reason, the HP of the resource and the count of hits, for
    example `Fir died, HP 0 after 10 hits`. An actor that is not a tree, an ore, a fish swarm or a wreck fails
    the step.
  - The step does not check the skill. Use `&skill <skill id>,<level>,0` to teach it first. The server sends
    SKILL_SRC with fight state `NoExpend` when the SP or the energy is too low.
  - `wait-hit` takes the first hit after the previous `wait-event` or `wait-hit`, as `wait-event` does. `attack` uses
    up the hit that kills, so after a one-hit kill `wait-hit` on that actor waits for its time limit.
  - `fight` sends one fight ask with the world id and the handle of the player and does not check the ask. The server
    checks the fight area, the 6 m distance, the Medal of Valor and the open invites. It tells a refusal only with a
    server notice, for example "Please invite in designated range". Wait for `SystemMessageReceivedEvent`.
  - An ask that the server accepts gives a `FightInvitedEvent` to the inviter too. The server starts the fight only
    when all players answer yes, the inviter included. The game client answers yes for the inviter by itself; the CLI
    does not. After `fight`, run `wait-event FightInvitedEvent` and `accept`. Then `wait-event MapEnteredEvent`
    waits for the map change to `teampk`.
  - Put a name with a space in double quotes: `gather "Iron Ore"`. `say` sends its full text, quotes included.
  - `&summon` in a town gives no monster. Teleport out of town first.
- Craft
  - `craft` runs one craft of a craft skill, `manufacturing`, `analyze`, `crafting` or `cooking`, as the craft window
    does. It talks to the NPC, by its world id or by the name of the nearest NPC in sight, and waits for the craft
    window (600). It fails when the NPC opens the window of another craft skill.
  - The bag slots are one word with a comma between slots, in the order of the window: fairy, blueprint, tool and 3
    materials (6 slots), for `analyze` fairy, tool, equipment and catalyst (4 slots). `-` is an empty slot, for example
    `15,22,16,17,-,-`.
  - It sends Start (80) and waits for the run time (601). A run time of 0 fails the step with the server notices
    that came during the step, for example `the server rejected the run (Fairy skill level do not match tool level)`.
  - The answer: `manufacturing`, `analyze` and `cooking` take the seconds after which the step sends Stop. A stop
    time that is not less than the run time sends the Finish at the end of the run time. `cooking` sends the percent
    of the run time that passed, truncated, so 100 at the end of the run time. `crafting` takes `big` (1) or `small`
    (0) and bets at once after the run time arrives. The Start of `crafting` and `cooking` has the extra short of
    the game client.
  - It waits for the result (602) and gives the product bag slot, the result text and the run time, for example
    `product in bag slot 27, text "11" after a run of 6 s`. The text is the quality for `manufacturing`, the dice
    `d1,d2,d3` for `crafting` and the cooking value for `cooking`. `analyze` gives `result <n>` in place of the bag
    slot and the target number of the 601 as `with the run text "<n>"`. A result with no product fails the step. The
    server notices of the step come at the end in brackets.
  - The step always ends with the unlock (29) after the window opened, also when it fails, so the character can
    move again. Each of the three waits (600, 601, 602) has the time limit of the step.
  - The step does not check the slots. The server checks them: a Start with bag slots that do not fit the blueprint
    fails the step with the notice.
- Trade
  - `trade` sends one trade request (312) with the world id of the player and does not check it. The server finds
    the target only within 10 m of the requester. A target that is further away gives the system message "Invited
    player has left the game!". The server refuses a requester below level 6 with "Level too low,unable to trade!".
    The target gets a `TradeRequestedEvent`.
  - `accept` of a trade request sends 313. The server then sends a `TradeStartedEvent` to both players.
  - `cancel-trade` sends 315 to the partner of the open trade, which the last `TradeStartedEvent` names, and closes
    the trade at once. It fails when no trade is open. The server sends a `TradeCancelledEvent` with the id of the
    player who cancels to both players. `wait-event TradeCancelledEvent` waits for it.
  - A trade ends also with a `TradeCancelledEvent` from the server, for example when the other player logs out.
  - `trade-put`, `trade-take`, `trade-gold`, `lock-trade` and `confirm-trade` send 316, 316, 319, 317 and 318 to the
    partner of the open trade, with no check. They fail when no trade is open. `trade-take` takes the bag slot of the
    own item from the last `TradeItemAddedEvent` of that slot, and fails when the slot has no own item. The server
    sends `TradeItemAddedEvent`, `TradeItemRemovedEvent` and `TradeGoldChangedEvent` to both players,
    `TradeLockedEvent` and `TradeConfirmedEvent` to the other player only, and `TradeFinishedEvent` to both when both
    players confirm. A refusal comes only as a system message. The trade ends at `TradeFinishedEvent`.
- Skills
  - `upgrade-skill` sends one skill upgrade and waits for the skill bag MODI that holds the skill. The result gives
    its new level. The server sends no reply to a refused upgrade, so a refusal fails the step at its time limit.
  - The upgrade needs skill points. `&attr 7,<points>` sets the skill points, `&skill <skill id>,1,0` teaches a skill.
- Stat points
  - `spend-stat-point` sends one point to the base stat and waits for the AttributeSync REASSIGN of the own character
    that holds the base stat. The result gives the new base value and the stat points left. The server sends no reply
    to a refused spend, only a system notice, so a refusal fails the step at its time limit.
  - The spend needs stat points. `&attr 6,<points>` sets the stat points.
- Skill states
  - `wait-state` takes the first state list of the own character after the previous wait, as `wait-hit` does. A state
    list is a 511 (`SkillStatesChangedEvent`), the list of the own character in the map enter (`MapEnteredEvent`) or
    in a character see (`CharacterAppearedEvent`), or the state block of a hit on the own character
    (`CharacterHitEvent.Target.SkillStates`). The state block of a cast only adds states, so it does not count.
  - The server sends a 511 each second for a character with at least one state, and one after each state change with
    notice. A character with no state gets no 511 each second, so `off` waits for the 511 of the removal.
  - The result shows the event with the state list, for example `state 43 is on, SkillStatesChangedEvent { WorldId =
    11, States = [{ Id = 43, Level = 1, TimeLeft = 00:00:30, Duration = 00:00:30 }] } arrived`. An empty `TimeLeft`
    and `Duration` is a state with no time limit, or a state of a hit block.
  - `cast` always sends a SKILL action, also for a toggle skill that is on. The CLI has no skill table, so it does
    not send STOP_STATE as the game client does. Use `stop-state` to turn a toggle skill off.
  - `stop-state` sends one STOP_STATE and does not wait. The server removes only a state that the player can cancel
    (43, 83, 99, 100, 101) and then sends a 511. It sends no reply to a refusal. Follow it with `wait-state <id> off`.
- Hotbar
  - `set-hotbar-slot` sends one hotbar slot and does not wait. Index 0-11 is page 1 of the main bar, 12-23 page 2,
    24-35 the second bar. Type 0 empty, 1 item (grid id = bag slot), 2 fight skill, 3 life skill, 4 sail skill (grid
    id = skill id). The server does not check the type or the grid id.
  - The server sends the slots only in EnterMap. To see a slot, log in again and read the `MapEnteredEvent`
    `HotbarSlots`. The event text shows the first 8 slots only.
- Ground items
  - The client keeps the ground items in sight from `GroundItemAppearedEvent` and `GroundItemDisappearedEvent`. A map
    entry clears them.
  - `pick-up` finds the item name in `artifacts/content/tables/items.json`, so it needs converted content. The other
    steps do not read it. A walk is a `move` to the item position and fails as `move` fails. The pick then waits
    for the bag change of the own character, or fails with the reason of an item failure, for example `Protected`
    for the loot of another party or `TooFar`.
  - `pick-up-all` sends from the own position and does not check the item table, so the server refuses an item that
    cannot be picked up. Follow it with `wait-event BagChangedEvent` for each pick.
  - Loot is protected for the party of the killer. Kill with the account that picks up, or with a party member.
- Party: `leave` and `kick` use the member list of the last `PartyChangedEvent`. `kick` sends the member's world id
  from that list.
- File mode run: the client checks all lines before it connects. Each step prints `line <n>: <step>: done, <result>` or
  `line <n>: <step>: failed, <reason>`. The first failed step stops the run. A lost connection fails a step that
  waits, and `sleep`. Exit code 0: all steps are done. 1: a step failed or did not parse. 2: a launch argument is
  missing or bad.

Example:

```text
# The move points are examples. Take real points near the position of T1 at the time of the run.
# The sight range is about 20 m.
play Observer
move 2158 2779.8
wait-actor T1 180
move 2169.75 2774.75
sleep 120
quit
```

## Live mode

`--live` listens on `http://localhost:7973/`. `--port <port>` changes the port. The listener needs no admin rights.
Start the client as a background process. It writes each step and its result to its output.

| Request        | Body          | Response                                                                    |
|----------------|---------------|-----------------------------------------------------------------------------|
| `POST /step`   | one step line | `done, <result>` with status 200, or `failed, <reason>` with status 422     |
| `GET /events`  | none          | the events that arrived since the last read, one on each line. Empty: none  |
| other requests | any           | status 404 with the two requests above                                      |

- One request runs one step, with the same rules as file mode. Lines that start with `#` are not comments here.
- A bad or unknown step, and a failed step, return `failed, <reason>` and the client keeps running. Live mode has no
  first-failure stop.
- A wait step keeps its request open until its event arrives or its time limit ends. Do not give `curl` a shorter
  `--max-time` than the time limit.
- Steps run one at a time. A step request that comes during a running step waits until that step ends.
- `GET /events` does not wait for a running step. It is independent of `wait-event`: an event that a wait step took
  is also in the events. The client keeps the newest 10,000 unread events.
- `quit` returns its result, then the process exits with code 0. A step request that waited behind `quit` returns
  `failed, the run has ended`.
- A port that is in use exits with code 3.
- `curl -d` sends the step as it is, also a GM command with `&` or `,`. Do not use `curl -f`: it hides the reason
  of a failed step.
