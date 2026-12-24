# Tales of Pirates Godot port

The Godot client and the content converter of the D3D9 game Tales of Pirates.

## Characters

**Character kind**:
The type of a character body: Player, Creature, Ship or Tower. It selects how the client loads the body.
_Avoid_: modal type

**Body**:
The part of a character entry that tells how the client builds the character: its kind, its rig and the fields of
that kind only.

**Player (kind)**:
A body made from the skeleton of a player rig and item meshes. NPCs and monsters can have it too. It is not the
player control type.

**Creature (kind)**:
A body that is one model file with its own skeleton. Monsters, NPCs, trees, ores and wrecks use it.

**Ship (kind)**:
A body made of part models: hull, bow, engine, flag and up to four propellers. The hull plays the actions, and the
other parts attach to the hull.

**Tower (kind)**:
A body made of part models: base, head and tube. The head plays the actions. The head attaches to the base, and the
tube attaches to the head.

**Loot**:
The items that a monster can drop when it dies, each with a chance from 0 to 1. Quest loot drops only for a player
whose quest needs the item.
_Avoid_: drop

**AI skill**:
A skill that the monster AI uses, with the chance that the AI selects it.

**Rig**:
The data that tells how a body moves: an optional skeleton file, a list of clips, and the actions that play the
clips. Its id is the legacy action set id, so each id is unique for all kinds.
_Avoid_: action set (only the legacy name of the rig id)

**Clip**:
One animation of a rig. It comes from the glb that drives the body or from a different glb file, and can name an
animation in that file that has a different name.

**Animation event**:
A named time in a rig action, for example `hit` or `footstep`. The client sends it to listeners when the clip
passes that time. The client also sends `begin` and `end` for every action, which `rigs.json` does not write.
_Avoid_: rig event, key frame (only the legacy source of the time)

**Dummy**:
A numbered attach point on a model, the `dummy_<n>` node. Effects and held items attach to dummies.

**Attached effect**:
An effect that stays on a character all the time, at the dummies that the effect record lists.
_Avoid_: FeffID, dummy effect

**Transition**:
A body motion that code makes, with no clip, when a character spawns or dies, for example a fade, a sink or a
helix.
_Avoid_: behave, behaviour

**Knockback**:
The arc that throws a killed character away from its attacker. The character entry gives the chance of a knockback.
_Avoid_: fly off, die action

**Rest action**:
The action that a character plays when the server spawns it in the rest state.
_Avoid_: dormancy, sleep

**Rest**:
The ground sit of a player character that the `rest` key (default Insert) turns on and off. The character plays action
16 (`seat`) one time and keeps the last frame. On the server it runs skill 202, which makes recovery faster. A move,
an NPC click or a scene event click stands the character up first. Not the rest action of a spawned monster.
_Avoid_: seat, insert state (only the legacy names `POSE_SEAT` and `CInsertState`)

**Mount**:
The body of the character that a player rides when the player equips a mount item (slot 18). It is a body only, with
no nameplate, head mark or click target. It follows the rider and plays its waiting or run action, and the rider
plays the rider action of its mount item and sits higher. An attack, a skill or a death hides the mount for that
action. The mount item has the seat of the rider: a dummy of the mount, a rider height, an offset and a rider action
for each body type. A player in the player killing state, on a ship or with the Show mounts setting off has no mount.
_Avoid_: horse, pet

**Flight state**:
The state of a player character with flying wings and no mount: wings in slot 14 with a durability above 0 and a
maximum energy from 950 to 959 (the wing prefix 95). The character plays the fly actions 42 to 45, and its head mark and nameplate
are higher. Only a look with item data changes the flight state.
_Avoid_: fly mode, levitation

## Effects

**Particle effect**:
An effect that is a list of systems and strips. It comes from a `.par` file.
_Avoid_: part control (only the legacy name `CMPPartCtrl`)

**Model effect**:
An effect that is a list of sub-effects that start together. It comes from a `.eff` file.
_Avoid_: model eff (only the legacy name `CMPModelEff`)

**System**:
One particle system of a particle effect: a set of modules that spawn, move and end its particles.
_Avoid_: part sys (only the legacy name `CMPPartSys`), system type (the original type is replaced by a module set)

**Sub-effect**:
One mesh track of a model effect: a mesh, a texture, a blend class and keyframes.
_Avoid_: I_Effect (only the legacy name)

**Strip**:
The ribbon between two dummies of a particle effect. It is not the original system type 6, which shows one static
mesh or model effect.
_Avoid_: CMPStrip (only the legacy name)

## Items

**Equip slot**:
A numbered place on a character that holds one worn or held item, for example 2 for the body or 9 for the right
hand. An item lists the equip slots that it can go into.
_Avoid_: equip link, link

**Occupied slot**:
An equip slot that an item also takes when it is equipped, in addition to the equip slot it goes into. A two-hand
weapon occupies the slot of the other hand.
_Avoid_: need link, blocked slot (a bag slot past the bag capacity)

**Safe level**:
The highest forge level that an item gets with no risk. Above the safe level, a forge attempt can fail. Above the
max level of the item, a forge attempt always fails.
_Avoid_: forge cap, steady value

**Apparel**:
An item that changes how a character looks. It goes into an apparel equip slot and shows over the body part of that
slot. It has no durability. The original marks it with maximum durability 25000 and maximum energy 0.
_Avoid_: fashion, costume

**Rarity**:
The rank of a weapon, a piece of armor or an accessory, from 0 to 9, that sets the colour of its name. The item table
fixes it for some items. For other items, the server rolls it when it creates the item.
_Avoid_: quality, grade

**Cargo item**:
An item that goes into the ship's cargo when a character picks it up at sea. A ship can throw it, and it can stay in
the cargo when the ship loads.
_Avoid_: cabin item, pick-to

**Item repair**:
The player pays an NPC to bring the durability of an item in the bag or of an equipped item back to its maximum.
It is not the ship repair at the harbor NPC.
_Avoid_: fix, mend

**Repair state**:
The state that a repair NPC option starts. While it is active, a left click on an item asks the server for the price
of an item repair, and the repair cursor shows. It stays active after each repair, until the player ends it.
_Avoid_: repair mode, repair window

**Blueprint**:
An item of type 69: Manufacturing, Crafting or Cooking Blueprint. It holds one recipe: up to three materials with their
counts, the product, the uses left and the Fairy Coin cost. It goes into the blueprint slot of a craft window.
_Avoid_: recipe, formula

**Sealed blueprint**:
An item that turns into a random blueprint when the player uses it: Blurry, Encrypted, Sealed or Invocation Blueprint.
It never goes into a craft window.

## World

**Scene event**:
A thing in the world that the player clicks to make the server act, for example a portal. The server puts it on a
ground item or a character. Its row in `scene-events.json` (legacy `objevent.txt`) gives how it triggers, the cursor
and who can use it: all, a character on foot or a ship.
_Avoid_: object event, event entity

**Posture object**:
An invisible scene object of kind Posture that puts the character in a pose: Sit on a bench or Lean on a wall. Its
row in `scene-objects.json` gives the posture, the anchor and the yaw, from the `chair` box or the `wall` mesh helper
of its legacy model file.
_Avoid_: dummy object, chair object, pose object

**Portal**:
A scene event on a ground item that moves the player to a place on the same or a different map. A static portal comes
from the `swhmap` table of the map, and a dynamic portal from a Lua script. The legacy client calls it a jump point.
_Avoid_: jump point, switch point, map entry (outside the legacy server)

**Area**:
A named part of a map, from the area table, with a kind: city or field. Each map tile holds an area id, and id 0 is no
area. Area borders do not follow safe zone borders, and some land tiles have no area.
_Avoid_: island (only the legacy name of the tile field), region

**Zone type**:
The kind of the area on a tile, City or Field, or none when the tile has no area. The zone banner and the loading
screen show it as a word.
_Avoid_: area kind (outside the area table)

**Zone rule**:
What players can do on a tile: Safe (no fight), Battle (fight) or PK (player killing). Safe comes from the not-fight
flag of the tile. PK comes from the server for a whole map, not from the tile.
_Avoid_: zone type, fight zone, region flag

**Area rule**:
The zone rule that most of the land tiles of an area have. The zone banner shows it, because one area can have safe
and battle tiles.

**Sea region**:
A tile with no area. Its title is the map name and "Sea Region", for example "Ascaron Sea Region".

**Zone banner**:
The band at the top of the screen that shows the zone type and the area name when the player enters a new area, and
after a map load.
_Avoid_: big text (only the legacy name of the title-only form)

**Screen text**:
One line of text over the world, one third down the screen, that fades out. Each screen text also gives a system
message with the same text. The client shows it where the original calls `ShowMidText` or shows a message box, for
example for the progress of a quest and for a screen notice from the server. It also shows it for each world text
that the original does not have.
_Avoid_: mid text (only the legacy name, `ShowMidText`)

**Respawn**:
The return of a dead player to life, at a place the player or the server selects: the town, the same place, or the
town of the map. The server applies it when the wither time ends, as a map entry.
_Avoid_: relive (only the legacy name of the packets)

**Navigation node**:
A connected group of walkable cells in one chunk, for one movement terrain: land or sea. The navigation nodes of a
chunk are numbered in the row order of their first cell. An empty chunk is one sea navigation node.
_Avoid_: region, island, area

**Navigation graph**:
The graph of all navigation nodes of a map for one movement terrain. An edge joins two navigation nodes of adjacent
chunks that touch across the chunk border. Each map file holds a land graph and a sea graph.
_Avoid_: navmesh, route graph

**Navigator**:
The client part that walks the player to a far target on the same map, in legs. A path on the navigation graph gives
the chunks that the route goes through. The pathfinder searches each leg in its window.
_Avoid_: auto walk, auto path, route

**Leg**:
The walk of the navigator from one waypoint to the next. The first leg starts at the player position. The pathfinder
searches each leg as a complete path.
_Avoid_: hop, segment

**Waypoint**:
The target of one leg of the navigator: a crossing cell between two navigation nodes on the route, or the final
target.
_Avoid_: hop

## Ships

**Own ship**:
A ship that belongs to the player's character. The server sends the own ships in the map entry. The client keeps
them as data and makes a node for one only when it is in the world.
_Avoid_: boat (only the legacy names: the C++ code, `Top.Legacy.Protocol` and `Top.Legacy.Tables`), vessel

**Dock**:
A harbor place where own ships stay, with a number. A ship stays at the dock where it docked last. On the map, a dock
is a character with the dock scene event, named "Docked". As a verb, to dock is to bring the ship to a dock: the
player clicks the dock from the ship, the character comes back on land at the dock, the ship leaves the world and
stays at that dock, and the character becomes the main character again. The legacy protocol layer keeps the legacy
name berth (`CMD_MC_BERTH_LIST`, `BerthList`). The client and the client messages use dock.
_Avoid_: berth (outside the legacy protocol layer), harbor slot, land (for the action)

**Launch**:
The player takes an own ship from a dock to the sea through the harbor NPC. The ship comes into the world, the
character leaves it, and the ship becomes the main character.
_Avoid_: set sail (only the text of the NPC option), luanch (only the legacy name)

**Salvage**:
The player pays at the harbor NPC to bring a sunk own ship back. The salvage list shows sunk ships only; after the
salvage the ship can launch again. Salvage, repair, refuel and upgrade use the same dock list window with another
list type.
_Avoid_: rescue (only the text of the system message)

**Repair**:
The player pays at the harbor NPC to bring the endurance of a live own ship back to its maximum.
_Avoid_: fix

**Refuel**:
The player pays at the harbor NPC to bring the supply of a live own ship back to its maximum. The legacy protocol and
the list type call it supply (`BERTH_SUPPLY_LIST`).
_Avoid_: supply (outside the legacy protocol layer), resupply

**Upgrade**:
The player raises the level of a live own ship at the harbor NPC (`BoatLevelUp`, list type 6).
_Avoid_: level up (only the legacy name)

**Main character**:
The character that the movement, the camera and the pickers are bound to: the player's character on land, the own
ship at sea. The server names it in the map entry and in the change notice.
_Avoid_: controlled character, focus character (only the legacy names)

**Owner**:
The player's character that a character belongs to. The owner of a ship is the character that has the ship. A
player's character is its own owner. The server sends the owner id and name in each appear packet.
_Avoid_: community (only the legacy name), master

**Durability**:
The HP of a ship.
_Avoid_: sailors (only the text of the legacy sail form)

**Fuel**:
The SP of a ship.
_Avoid_: cannon (only the text of the legacy sail form), supply (for the value)

**Cargo**:
The items that a ship carries. The server keeps them in the kitbag of the ship. The player sees them in the cargo
section of the ship info window, with one cell for each slot of the ship capacity.
_Avoid_: hold (only the legacy form name), cabin, room (only the legacy form name `frmShipRoom`)

**Ship info window**:
The window that a click on the ship portrait of the HUD at sea opens. It shows the attributes and the cargo of the
ship. A second click on the portrait closes it.
_Avoid_: ship build form, `frmShipBiuld` (only the legacy form name), ship attribute window

**Ship build**:
A ship under construction at a ship builder NPC. The server keeps one for each player, from the NPC option until the
build, the cancel or a new build. It has a ship type and one choice for each part; the server sends its parts, its
stats and its cost after each part change.
_Avoid_: boat construction (only the text of the system messages), create boat (only the legacy names)

**Ship build window**:
The window of a ship build: a 3D view of the ship, the name field, a row with arrows for each part, a bar for each
stat and the cost. Confirm builds the ship, Cancel ends the ship build.
_Avoid_: ship factory, `frmShipBiuld` (only the legacy names), ship building window

**Part option**:
One of the parts that a ship type can have in one part slot, from the ship table (`shipinfo.txt`). The server and the
packets name a choice by its index in the option list of the slot. The hull has one option.

**Bow**:
The part at the front of a ship. The legacy protocol calls it header (`byHeader`, `sHeader`).
_Avoid_: header (outside the legacy protocol layer), fore, head

**Component**:
A ship part with no model, for example a fishing net. The legacy protocol calls it equipment (`byEquipment`).
_Avoid_: equipment (for ships, outside the legacy protocol layer), sign

## NPC dialogs

**NPC dialog**:
The window and the exchange in which a player reads the text of an NPC and selects its options. The legacy client and
the legacy protocol call it "talk" (talk page, function page, close talk, request talk). The client and the client
messages use "NPC dialog". Only the legacy protocol layer keeps the legacy names.
_Avoid_: talk (outside the legacy protocol layer), NPC chat

**NPC shop**:
The window in which a player buys the items of an NPC, page by page (Weapons, Armor, Other), and sells items from
the bag to the NPC. The "Trade" option of an NPC dialog opens it. A sale gives half the item price. The legacy client
calls it the Item Trade window, and the legacy protocol calls it the trade page (`CMD_MC_TRADEPAGE`, request trade).
Only the legacy protocol layer keeps the legacy names.
_Avoid_: trade (the word for a player trade), store (the word for the item mall)

**Blacksmith window**:
The window that the six Blacksmith options of an NPC dialog open: Forge, Socket, Combine, Effectiveness, Equipment
Upgrade and Gem Extraction. Each option is one kind of the window, with its own slots for bag items. The player puts
the items in and asks the server, which sends the cost and the result. The legacy client has three forms for them
(forge, make-equip and purify), and the legacy protocol calls them forge (835), milling (837), unite (836), upgrade
(834), purify (849) and get stone (872), with the forge ask and answer packets. The client messages use the server
word forge for the work of all six options: `ForgeKind` is the option, and the forge cost and the forge result are
the server answers. Only the legacy protocol layer keeps the other legacy names.
_Avoid_: forge window (for the whole window), milling, unite, purify, tichun

**Bank**:
The personal item storage of a character, which a banker NPC opens. It has up to 48 slots.
_Avoid_: storage, warehouse, vault

**Vault**:
The item storage of a guild. What a member can do with it depends on the guild permissions of the member.
_Avoid_: guild bank, bank

**Sea trade window**:
The window that the harbour "Cargo Trade" option opens. It shows the sea trade items of the NPC above the cargo of one
docked ship. The legacy client calls it `frmSeaTrade`, and the legacy protocol calls it `TRADE_GOODS`. Only the legacy
protocol layer keeps the legacy names.
_Avoid_: bourse, sea market

**Sea trade item**:
An item that an NPC sells in the sea trade window. It has a stock, a current price and a level. It goes into the
cargo. The legacy protocol calls it goods (`TradeGoods`, `ROLE_TRADE_*_GOODS`).
_Avoid_: goods, trade goods, commodity

**Commerce Permit**:
The bag item (item type 45) that sets the level of the sea trade items that the player can buy and makes the sale tax
lower.
_Avoid_: trade permit, cess item

**Sale tax**:
The gold that the server takes from a sea trade sale. The legacy server calls it cess.
_Avoid_: cess

**Black market window**:
The window of the black market exchanges of an NPC (exchange data 571 and 575), with a "Received" grid. The legacy
client calls it `frmBlackTrade`.

**Black market exchange**:
One entry of the black market window, to give N of one item and receive M of another item. Also the action.
_Avoid_: redeem, trade, offer

## Quests

**Quest**:
A task that an NPC gives to a player, with objectives and rewards. The legacy client, the legacy server and the
legacy protocol call it "mission" (mission page, mission log, `CMD_MC_MISPAGE`). The client and the client messages
use "quest". Only the legacy protocol layer keeps the legacy name.
_Avoid_: mission (outside the legacy protocol layer), task

**Quest page**:
The page of the NPC dialog that shows one quest of the NPC: its text, objectives and rewards, with Accept or
Complete.

**Quest log**:
The quests that the player has accepted, at most 10, each with its state: in progress, complete or failed. The Quest
window shows it.
_Avoid_: mission log, journal

**Objective**:
One thing that a quest needs: an item count, a kill count or a text.
_Avoid_: need (only the legacy name)

**Pinned quest**:
A quest of the quest log that the HUD shows as a quest card.
_Avoid_: tracked quest

**Coordinate link**:
A map point `(x, y)` in a quest or NPC text, with an optional place name, that the player clicks to go there with
the navigator.
_Avoid_: j tag (only the legacy markup letter)

**Head mark**:
The 3D model that turns over the nameplate of a character: a GM mark or a quest mark, never both. The GM mark wins.
It shows whether the nameplate shows or not.
_Avoid_: NPC state item, sign

**Quest mark**:
The head mark of an NPC that shows its quest state for the player: yellow when a quest is ready to turn in, green
when a new quest is available, gray when a quest is in progress. Only the server changes it.
_Avoid_: mission state, sigh

**GM mark**:
The head mark of a character with a GM level, also the own character. GM levels 21 to 30 show the event GM model
(legacy `hd.lgo`). The other levels show the GM model.

## Chat

**Channel**:
One audience of chat text: Local (the players in sight), Party, Guild, PM, World, Trade, System or Conversation.
_Avoid_: chat type, chat mode

**System message**:
A message in the System channel. The server sends the text, or the client makes it where the original calls `SysInfo`
or `ShowMidText`. A language change does not change a system message that the chat already has.
_Avoid_: server notice, system line, notice, sysinfo

**Toast**:
A short text on a lobby screen about an action that the player did a moment ago: for example "At least 3
characters". It shows on the screen for some seconds. The lobby has no chat, so only the lobby has toasts. In the
world, the same kind of text is a system message.
_Avoid_: notification, popup, client notice

**PM**:
A message from one player to one other player, in the PM channel.
_Avoid_: whisper, tell, private chat, direct message

**Conversation**:
A private chat of 2 to 50 invited players. Players join, leave and add other players.
_Avoid_: chat room, group chat, dialog, session (outside the legacy protocol layer)

**Emoticon**:
A small picture inside a message.
_Avoid_: face, emoji, smiley

**Mood**:
An animated face that a player shows over the head of their character for some seconds.
_Avoid_: brow, heart, emote

**Speech bubble**:
The text of a Local message that shows over the head of its speaker for some seconds.
_Avoid_: head say, chat bubble, overhead text

**Broadcast**:
A text from a GM or a server script to all players in the world. It shows in a box near the top of the screen, does
not move and does not go to chat. It is not a system message.
_Avoid_: GM notice, GM say, announcement, banner

**Scroll line**:
The line at the top of the screen where a short text from the server moves from right to left. The text does not go
to chat.
_Avoid_: scroll banner, scroll notice, ticker, banner

## Combat


**Monster info window**:
The window with the stats and the loot of one monster type: the stats of the original, the behaviour rows (attacks on
sight, attack range, critical rate), up to 15 loot items and the quest loot. The experience and each chance include the
server rates of the player. Alt + left click on a monster opens it, with no attack. It keeps that monster until the
player closes it or opens it for another monster.
_Avoid_: monster info form, mob info

**Attack sign**:
The mark on the character that the player attacks or casts a skill on: a red crystal over its nameplate and a ring on
the ground under it. The ring is red on an enemy and blue on an ally. It shows after the click, not on hover. It follows
the character, and it hides when the attack stops.

**Damage number**:
The number that shows an HP change of a character when its hit shows. A miss shows the word MISS, and a critical hit
also shows the word CRITICAL over the target.
_Avoid_: hit number, floating text

**Attack**:
The repeated hits with the default skill on one monster or one PK enemy, from one click until a stop. The character
walks into attack range, and the server repeats the hit.
_Avoid_: trace attack (only the legacy name), auto attack (see skill repeat)

**Attack range**:
The radius of the character, plus the radius of the target, plus the distance of the skill. The server decides whether
a target is in attack range.

**Skill**:
An action that a character or a ship uses on a target, on the ground or on itself. It has a level, and the server
decides its result.
_Avoid_: magic, spell

**Default skill**:
The skill that a click on a monster uses. When the equipment changes, the server makes the active skill of type default
the default skill. On a ship, the default skill is the ship's cannon skill, and it comes back to the land skill when the
player leaves the ship.
_Avoid_: inborn skill (only the legacy enum), normal attack

**Skill state**:
A timed state on a character that a skill or an item adds. It can stop actions and show an effect and an icon. The
server sends its level and its time.
_Avoid_: skill effect, skilleff (only the legacy file name), buff and debuff (only for a helpful or a harmful skill
state)

**State list**:
The skill states of one character in sight, each with its level and, when the server sent it, its time left. A state
packet and the state block of a hit replace the whole list. The state block of a cast only adds and changes states.
_Avoid_: buff list, state manager

**Area state**:
A skill state on map cells. It goes to each character on those cells, and stays on that character for a time after the
character leaves the cells. The cells are 2 m squares, not an area of the area table.
_Avoid_: ground state, cell state

**Harmful skill state**:
A skill state that hurts its character. A fixed list of state ids in the converter marks it, because the legacy data
has no such mark. A skill state that is not harmful is a helpful skill state.
_Avoid_: debuff, negative state

**State icon**:
The icon of a skill state on the HUD, on a party frame or over a nameplate. A dark fill grows from the top as the time
of the state runs out.
_Avoid_: buff icon, state bar

**State restriction**:
An action that a skill state stops: walk, attack, skill or item use. While the state is on, the client refuses that
action and the server refuses it too.
_Avoid_: crowd control, disable

**Toggle skill**:
A skill with a bound skill state. The skill is on while the character has that state. A cast turns it on, and a use
while it is on asks the server to remove the state. The server decides when it is off.
_Avoid_: active skill (the opposite of a passive skill), buff skill

**Charged slot**:
An equip slot that a skill state charges, for example slot 7 for the Thunderstorm state, when the item in that slot
has item type 29. The cell of the slot and the hotbar slots of its item show the white frame of a toggle skill.
_Avoid_: charge slot, charged item

**Cast**:
One use of a skill, from the start of its action to its last impact.

**Hit result**:
The result of one SKILL_TAR for one target: miss, critical, attributes, death, push back.

**Hit queue**:
The hit results of one attacker that wait for their hit trigger.

**Hit trigger**:
The moment that releases the hit queue: the pose start, the `hit` animation event, the pose end or the impact of the
last projectile. The skill table sets it.

**Armed skill**:
A skill that the player selected and that waits for a target. The next left click on a valid target, or on the ground
for an area skill, casts it. It stays armed until its cast starts or the player cancels it. A skill on the caster
itself, or with no range, is never armed: its cast starts at once.
_Avoid_: ready skill (only the legacy name), selected skill

**Cooldown**:
The time after the start of a cast before the character can cast the same skill again. Each skill has its own
cooldown, and the skill level sets its length. The default skill has no cooldown. A cast that the server does not start
gives no cooldown.
_Avoid_: resume time (only the legacy name), cold down

**Skill range indicator**:
The ring on the ground around the character that shows the attack range of the armed skill. It shows only while a skill
is armed, not for the default skill.
_Avoid_: range circle

**Area marker**:
The mark on the ground that shows where an area skill hits: a circle, a square, a line or a fan. It follows the mouse
pointer, or the target for a skill that hits around its target. The characters in it get the attack tint. It is red
for a harmful skill and blue for a helpful skill, as the attack sign ring.
_Avoid_: AoE indicator, skill area cursor

**Skill repeat**:
The cast of one skill on the same target or the same ground point again and again, which a Shift + left click starts.
Any other left click stops it.
_Avoid_: auto attack (only the legacy name)

**Top level**:
The highest level of a skill that the job of the character can get. A job that cannot learn the skill has no top level
for it.
_Avoid_: max level

**Skill upgrade**:
One more level of a skill, for skill points. Each click on the upgrade button asks the server for one level.
_Avoid_: skill learn (only for a skill that the character does not have)

**Skill bag**:
The skills that the server says the player's character has, each with its level, its state and the values of its
current level. A ship has no skill bag: at sea, the ship uses the skill bag of its owner.
_Avoid_: skill list

**Skill points**:
The points that the player spends on skill upgrades. Fight and sail skills use one count, life skills use a different
count.
_Avoid_: TP (only the legacy name)

**Passive skill**:
A skill that the player does not cast. It shows in the skill window, but it cannot go on the hotbar.

**Skill item**:
An item that casts a skill when the player uses it. It does not use the item use request.

**Fairy skill**:
A skill of a fairy item. It is not in the skill bag, and the player does not cast it.
_Avoid_: elf skill (only the legacy name)

**Life skill**:
A skill that shows in the Life tab of the skill window, for example a skill that gathers from a resource, the Repair
skill or Set Stall. Life skills use their own skill points.

**Resource**:
A tree, an ore, a fish swarm or a wreck that a life skill gathers from. Its HP is the number of gathers left. A
building that the Repair skill repairs is not a resource.
_Avoid_: node, resource node

**Gather**:
One cast of a life skill on a resource.

**Craft skill**:
One of the four life skills Manufacturing, Cooking, Crafting and Analyze. The player never casts it: an NPC opens its
craft window, and the skill level only gates what the player can make there.
_Avoid_: crafting skill (Crafting is one of the four), compose, make item

**Craft window**:
The window that a craft NPC opens for one craft skill.
_Avoid_: compose form, life skill form

**Crafting**:
Only the craft skill 340, at the Big Furnace. Not a name for the four craft skills together.

**Hotbar**:
The slots that the player fills with skills and items, in two bars: the main bar and the second bar. A key or a click on a
slot uses its skill or item.
_Avoid_: shortcut bar, fast bar (only the legacy names)

**Hotbar slot**:
One place on the hotbar. It is empty or holds one skill or one item of the bag. An item slot holds the item, not
the bag cell: it follows the item when the item moves in the bag, and it goes to a different stack of the same item when
its stack runs out.
_Avoid_: shortcut, shortcut slot, fast command (only the legacy names)

**Main bar**:
The part of the hotbar with two pages of 12 slots. Only one page shows. The F-keys use the page that shows.

**Second bar**:
The part of the hotbar with 12 slots that always show. The number row uses it.
_Avoid_: top bar (only the legacy name)

## Trade

**Trade**:
An exchange of items and gold between two players near each other, on land. The legacy client and the legacy protocol
call it the character trade (`CHARTRADE`), and the cargo trade between two ships is its other type. Only the legacy
protocol layer keeps the legacy name.
_Avoid_: character trade, player trade (outside the legacy protocol layer), exchange

**Trade request**:
The question of one player to another to start a trade. The target sees it as a trade card in the same queue as the
party invites, and accepts or declines it. The client keeps it in that queue as an invite of the kind Trade. The server
keeps no request.

**Trade session**:
The open trade of the client, from the trade page (815) to the trade cancel (813) or the trade result (818): the trade
kind, the requester, the acceptor and the two trade sides. While it is open, the player menu does not open and Esc
cancels the trade.

**Trade window**:
The window that shows the trade session next to the bag: the side of the other player at the top, the own side at the
bottom, and Cancel, Lock and Confirm. The legacy client calls it `frmPlayertrade`.

**Trade side**:
The part of a trade that one player gives: 18 trade slots, the gold, the lock and the confirm. The side of the other
player shows only after that player locks.
_Avoid_: offer

**Trade slot**:
One of the 18 places of a trade side for one bag item or stack. The server permits 18 (`ROLE_MAXNUM_TRADEDATA`); the
legacy client showed 12.

**Lock (trade)**:
The step that fixes the items and the gold of a trade side. After it, that side cannot change. The legacy protocol
calls it validate data (`CHARTRADE_VALIDATEDATA`).
_Avoid_: validate, ready

**Confirm (trade)**:
The step after both sides lock. When both players confirm, the server makes the trade. The legacy protocol calls it
validate (`CHARTRADE_VALIDATE`).
_Avoid_: accept (the word for a trade request), validate

## Stall

**Stall**:
The items that a player sells to the players near, with a count and a unit price for each, while the player stands
in one place. The life skill Set Stall (241) sets it up, and the skill state Set Stall (99) marks the seller. The
legacy client calls it booth (`CBoothMgr`, `frmBooth`); the legacy protocol and the server call it stall.
_Avoid_: booth, shop (for a player), vendor

**Seller**:
The player who has the stall open. The seller cannot walk, attack, use skills or items, or talk to an NPC.

**Stall setup**:
The seller side of the client (`StallSetup`) from the click of Set Stall to the close of the stall: 6 slots for each
level of the skill, the stall setup items, and the open state after the stall start (858). The stall setup window
shows it.

**Stall setup item**:
One bag item in a slot of the stall setup (`StallSetupItem`), with the count and the unit price. The bag item shows
faded while it is in the stall setup.

**Offline mode**:
The state in which the seller and the stall stay in the world after the client disconnects. The seller asks for it
with the Offline mode button of the open stall. The server ends it after the stall interval (48 hours on the test
server), when the last item is sold, or at a new login to the account.

**Stall view**:
The buyer side of the client (`StallView`): the stall of one seller in 18 slots, from the stall data (854) to the close.
The stall window shows it.

**Stall sign**:
The board with the stall name over the head of each seller. A click on it views the stall. The stall signs key hides
the signs and the stall models of all sellers.

## Settings

**Setting**:
A value that the player changes in the settings window, for example the theme or the anti-aliasing.
_Avoid_: option (only an NPC dialog option or a ship part option)
