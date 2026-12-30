# Testing tools

Do not write a temporary script, scene or console tool to check a result. Use the tools below.

## Engine tests

`tests/OpenPKO.Client.EngineTests` runs GdUnit4Net tests inside Godot, headless, with no server. `dotnet test` from the
repo root runs them with all other tests. `dotnet test tests/OpenPKO.Client.EngineTests` runs only them. The user
environment variable `GODOT_BIN` must be the path of the Godot executable, not its folder.

A new test goes under `test/`, in the folder that follows the client code, with `[TestSuite]` and
`[RequireGodotRuntime]`. `TestContent` gives the converted content, and `FakeServerConnection` takes the place of the
server.

The full engine suite takes about 10 minutes in one process. `TestSessionTimeout` in its `.runsettings` stops a run
after 30 minutes. To get the results sooner, build once, then start some `dotnet test --no-build` runs at the same time,
each with a different `--filter`. One run uses about 1 GB of memory. `WorldSceneTests` has a third of the tests, so split
it by test name. In a new checkout, let one filtered run end first: it installs the gdUnit test runner, and parallel
first runs fail.

Headless Godot ignores the window size of `project.godot` and gives the root window 64x64. The autoload
`RootWindowSize` of the test project sets the size. The test project has its own `project.godot`: when you add an input
action to the client, add it there too.

The engine test project imports models on one worker (`top/import/worker_count=1`). The headless dummy renderer is
not thread-safe: two workers that make meshes at the same time crash Godot in `GltfDocument.GenerateScene`.

## godot-ai

godot-ai connects the agent to the developer's own Godot editor. Through its MCP tools the agent runs the client
from the editor, reads the live scene tree and UI controls, sends clicks and keys, takes screenshots and reads the
logs. The addon runs only in a visible editor. A headless editor skips it. The addon is in git, and `.mcp.json` pins
the server to the same version.

The editor is shared with the user and with other agents. Before `project_run`, read `editor_state`. A game that is
playing and that you did not start belongs to someone else: send it no evals and no input, and ask the user.

- Read logs with `logs_read` source `game` or `editor`. Source `all` returns mostly plugin readiness lines.
- To screenshot one component, instance its scene under a new `CanvasLayer` with `game_eval`. Call only C# methods
  with Variant parameters (`int?` is not one). An eval error stops the game at a break: stop it and run again.
- A `game_eval` runs for 8 s at most, then stops the game at a break. Do one step in each eval, for example one walk
  of 12 m. Get the tree from a node that stays in it, for example `get_tree().current_scene.get_tree()`.
- To walk the player, click the ground: send a left button press and release at
  `camera.unproject_position(world_root.to_global(Vector3(x, height, y)))`, where `x` and `y` are map units. Keep the
  point off the HUD. To put a character at a place before the check, use `teleport` of `OpenPKO.Client.Cli`.
- A press held longer than `PlayerController.HoldDuration` (0.2 s) changes the move to follow-the-cursor mode: the
  player follows the cursor until the next click. A press and a release in two `game_manage input_mouse` calls can be
  more than 0.2 s apart. Send both in one `game_eval` with `Input.parse_input_event`, or send the next click to stop
  the follow.
- Use `editor_screenshot` with `max_resolution` 800 or lower. Larger captures can fail with a transport error.
- Give `game_manage get_ui_elements` a `root_path` and a small `max_depth`. With no root, one call returns the full
  UI tree, about 30 KB.
- `filesystem_manage move` refuses a file that a scene references by path with no `uid`.
- godot-ai cannot enable an editor plugin, and `project_manage` refuses the `editor_plugins/*` keys. Ask the user to
  enable the plugin in Project Settings.

## Launch profile

In a debug build, or in a release export started with `--debug-mode`, a launch profile logs in and enters the world as a named character, with no clicks. A profile is
`%APPDATA%\OpenPKO\launch_profiles\<name>.json`, outside the repo:

```json
{ "Host": "127.0.0.1", "Port": 1973, "Account": "tester", "Password": "password", "CharacterName": "Hero" }
```

- Shell: `<godot> --path src/OpenPKO.Client -- --launch-profile <name>`.
- Release export: `artifacts/OpenPKO.exe -- --debug-mode --launch-profile <name>`.
- Editor: `project_run`, then `game_eval` with `get_node("/root/App").StartProfileLaunch("<name>")` at the main menu.
  Do not await in that eval: the scene change removes the eval node and stops the game at a debugger break.

A failure logs `launch profile failed: <reason>` and shows the main menu.

## Release export

The `Windows x64` preset exports the client to `artifacts/OpenPKO.exe`, next to `artifacts/content`:

```sh
dotnet build src/OpenPKO.Client/OpenPKO.Client.csproj &&
"$GODOT_BIN" --headless --path src/OpenPKO.Client --export-release "Windows x64"
```

## Crowd benchmark

Runs in a release export with `--debug-mode`, after the launch profile enters the world, then quits. Give the shell a
timeout: a failed launch profile does not quit. Measure with the window in focus, vsync off, on mains power.
`--disable-vsync` wins over the saved V-sync setting for the run and does not change it. A crowd benchmark run
ignores the saved FPS limits.

```sh
artifacts/OpenPKO.exe --disable-vsync -- --debug-mode --launch-profile <name> --crowd-benchmark count=300,seed=1,area=square,walkers=50
```

| Setting   | Default  | Values                  |
| --------- | -------- | ----------------------- |
| `count`   | `300`    | 0 or more characters    |
| `seed`    | `1`      | any integer             |
| `area`    | `square` | `square` or `circle`    |
| `radius`  | `20`     | circle radius in m, > 0 |
| `walkers` | `50`     | percent, 0 to 100       |
| `effects` | `false`  | `true` or `false`       |
| `steps`   | all      | the last step to run    |
| `idle`    | `60`     | step length in s, >= 30 |

With `effects=true`, each character has a fairy and a forged weapon with a refine glow, 30% have an aura, and each
character plays a random skill effect with a chance of 5% per second. A character that gets no glow logs a warning.
With `effects=false`, the crowd has the same characters, weapons and walks, with no fairy, aura, forge or skill effect.
`steps` stops the run after the given step, for example `steps=Idle`.
`idle` sets the length of the `Idle` and `SecondIdle` steps.

A `;` separates the scenes of a scene list. One launch runs the scenes one after the other, with one login and one
map load, and quits after the last scene. Each scene spawns its crowd again and starts with a `crowd benchmark
started with` row. Use a list such as A;B;A;B to compare two scenes, also for GPU time: the GPU clock changes from
run to run.

```sh
artifacts/OpenPKO.exe --disable-vsync -- --debug-mode --launch-profile <name> --crowd-benchmark "count=1000,steps=Idle,idle=30;count=1000,effects=true,steps=Idle,idle=30"
```

Steps: `Spawn` (until the last body shows), `Idle` (`idle` s), `SecondIdle` (`idle` s), `NamesHeld` (10 s, Shift held),
`NamesReleased` (1 frame), `LookChange` (20 characters change in one frame to item models that no crowd character
and not the player wears or has as a default, until the last new look shows). Each step logs a `crowd benchmark <step>` row that ends with the step
time in s. A row also has the effect renderer time and the simulation part of it, the live effects, the effect draws,
and the drawn effect instances. Each frame over 33 ms logs a `crowd benchmark slow frame <step>` row.

In a slow frame row, "after draw" includes the next frame's `process_frame` handlers (animation clock), and GPU time
is from a frame some frames earlier.

## Memory

The performance panel of the debug menu shows the GPU memory of the engine and the RAM of the process. The GPU
memory rows do not include the memory of the driver. To read all the dedicated GPU memory of the process, in MiB:

```powershell
((Get-Counter "\GPU Process Memory(pid_$((Get-Process OpenPKO).Id)_*)\Dedicated Usage").CounterSamples | Measure-Object CookedValue -Sum).Sum / 1MB
```

## OpenPKO.Client.Cli

`OpenPKO.Client.Cli` is a scripted second player on the live server. It runs a scenario file: log in, walk, wait for
actors and events, party actions, chat and GM commands, item use, attacks on monsters (`attack`, `wait-hit`), a duel
or party fight ask to a player in sight (`fight duel|party <name>`), a trade request to a player in sight, the items, gold, lock
and confirm of the open trade and its cancel (`trade <name>`, `trade-put`, `trade-take`, `trade-gold`, `lock-trade`,
`confirm-trade`, `cancel-trade`), skill
casts on a monster, a resource, a building, on self or on a ground point
(`cast <skill id> <character name | self | x,y>`), gathers from a resource (`gather <resource name>`), ground item
picks (`pick-up <item name>`, `pick-up-all`), skill upgrades and stat point spends (`spend-stat-point <stat>`).

```sh
dotnet run --project src/OpenPKO.Client.Cli -- --server <host>:<port> --account <name> --password <text> --scenario <file>
```

Live mode takes one step at a time over HTTP on `localhost`. Use it to try a flow step by step, when the next step
depends on the result of the last one. Start it as a background process, then send each step with `curl`. Each
request returns the result of its step. `quit` ends the process.

```sh
dotnet run --project src/OpenPKO.Client.Cli -- --server <host>:<port> --account <name> --password <text> --live
curl -s -d 'play Observer' localhost:7973/step
curl -s -d 'say &make 481,1' localhost:7973/step
curl -s -d 'wait-event PartyInvitedEvent 60' localhost:7973/step
curl -s localhost:7973/events
curl -s -d 'quit' localhost:7973/step
```

Steps, rules, live mode responses and an example are in `client-cli.md`. GM commands are in `gm-commands.md`.

## Live server

The server address and the test accounts are in `CLAUDE.local.md`. `T1` is on one test account and `Observer` on the
other. A character stays where it logged out, so read the position of `T1` from the `entered ...` line of the game
log before a scenario walks to it.

How to capture packets from the server is in `docs/agents/legacy-protocol.md`.
