# How AutoPalace works

A map of the code for someone who has to change it. It describes what runs, in what order, and who decides
what. The *why* of each rule lives next to the code; the history lives in git and the changelog.

## The big picture

AutoPalace does not fight. **VBM** (BossMod) fights, dodges and walks to monsters; **Mapping the Realm** (or vnavmesh) walks routes;
**Palantir** supplies the known trap locations that VBM and AutoPalace's walks steer around. AutoPalace is the conductor that
decides *what happens next* and, for short moments, takes control away from VBM to do something itself.

```
Plugin.cs ──► Runner.Update() every frame (throttled to 10/s)
                │
                ├─ outside the Palace ─► UpdateOutside   (Quarrymill, potions, the captain, queueing in)
                ├─ duty exit hall     ─► UpdateDutyExit
                └─ inside the Palace  ─► UpdatePalace
                                           ├─ the always-on guards (one call each, every tick)
                                           ├─ set cleared / dead?  ─► results, UpdateDead
                                           ├─ boss floor           ─► UpdateBoss
                                           ├─ ordinary floor       ─► UpdateExplore
                                           └─ UsePomanders
```

## Folders

Most of the code is the shared deep dungeon core, in the `core/` submodule (GitHixy/DeepDungeonCore, compiled
in from source: see `docs/CORE-PLAN.md`). Paths below without a repo are in the core's `src/`.

| folder | what's in it |
|---|---|
| `Engine` | the `Runner` (one class split over many `Runner.*.cs` files by topic) |
| `Game` | reading and acting on the game: `GameActions` (player, statuses, actions, items), `Palace` (the Deep Dungeon director, as a `PalaceSnapshot` each tick), `Walls` (collision rays), `Addons` (game windows), `Ids` |
| `Ipc` | the other plugins: `Vbm`, `Navmesh`, `Dependencies` (are they installed and loaded), `Knightshopper` |
| `Learning` | what it learns and remembers: `Brain`, `Bestiary`, `Telemetry`, `CommunityKnowledge`, `CommunityReporter`, `RunPresence`, `FightRecorder`, `FightSender`, `MapRecorder`, `Atlas` |
| `Dungeons` | `IDungeonProfile`: what sets one deep dungeon apart from another |
| `Windows`, `UI`, `Services` | generic windows (setup, leaderboards, changelog), `Theme` (every widget), logs, the update check |

What each plugin adds to the runner is listed in the core's `Engine/Runner.Contract.cs`: partial methods with a
body required (boss fights, the dungeon's own monsters, its timers, its item rules). A plugin
that misses one doesn't build. Everything else that differs between dungeons is data in its profile.

AutoPalace's own `src/` holds the Palace of the Dead: `Dungeons/PalaceProfile.cs`, `Engine/PomanderPolicy.cs`,
`Engine/Runner.Dungeon.cs` (its side of the contract), the boss tactics and adds (`Runner.BossTactics.cs`,
`Runner.Adds.cs`), `Runner.Hornet.cs` and the release notes (`UI/Changelog.cs`). AutoOrthos (GitHixy/AutoOrthos) is
built the same way for Eureka Orthos.

## One tick inside the Palace (`Runner.Floor.cs`, `UpdatePalace`)

1. **New floor?** `OnNewFloor` resets the floor's state, releases any hold on VBM, and asks the `Brain` for the
   floor's **plan** (`FloorPlan`: the play style, how many to pull, whether to open coffers, the emergency HP).
2. **The guards.** About 40 small methods, each doing one thing when its moment comes, then returning at once
   when it doesn't apply. In order, roughly:
   - keep VBM armed and on the right preset; back off from monsters; walk any pending safe route (`UpdateSafeNav`);
   - fight helpers: look away from gazes, interrupt and stun casts, dodge directional moves, keep clear of
     hornets, kill blow-ups in time, focus one target, timers for timed moves;
   - survival: tank mitigation, the last stand (invulnerability), Bloodbath and the ranged kit, potions
     (opening, last-ditch), learned big hits;
   - housekeeping: stat potions, food, closing stray windows, `Track` (the floor's record).
   Most guards are independent: each looks at the game and acts. The ones that move the character do it through
   a **halt** (below).
3. **Dead or set over?** Results screen, the death record, what to do next (`UpdateDead`, `Runner.AfterDeath.cs`).
4. **The floor itself.** `UpdateBoss` on boss floors (`FightBoss`: the Palace's `Runner.BossTactics.cs`),
   otherwise `UpdateExplore`.
5. **Pomanders.** `UsePomanders` builds a `PomanderContext` and asks the dungeon's rules (`DecidePomander`, the
   Palace's `PomanderPolicy`) what to use.

## Exploring a floor (`UpdateExplore`)

In priority order, the first one that wants the tick takes it and returns:

1. leave after the set if asked; guess where the Cairn is (`PredictedCairn`, `Runner.Atlas.cs`);
2. **in combat**: VBM fights; the guards above help;
3. **recovery**: before it, a monster that must not notice us (`NeverWake`, Orthos's Dread Beasts) within 18 y → our own walk
   somewhere clear (`KeepClear`), or, with one patrolling in front of the open passage, watch it from 14 y and walk past once the way
   is out of its notice (`SlipPast`, `KeepClearRule.Unseen`); with the passage closed and what's left to fight behind it, round it to a room on
   its far side (`WayPast`); then low HP or a bad debuff (`RecoveryRule`) → stand still, self-heal (healers, PLD), drink, wait (`HoldForRecovery`);
4. traps, the Cairn's safety, Sprint;
5. monsters asleep right by the open passage or on our way to it, pulled one at a time (`PassageGuards`); the **Accursed Hoard**, **coffers** (guarded ones, dropped ones);
6. a stone that killed the whole floor: the rooms left, for their coffers (`SweepRooms`, `FloorSweep`); the **atlas lookout**: nothing in sight → walk to where monsters usually stand (`AtlasLookout`);
7. **the Cairn**: open → walk to it (coffers a short walk off if the set has time to spare and no monster is around them, farther on 101-179 while no Steel is held for the boss, `Runner.CairnCoffers.cs`, `CofferDetour`) and stand on
   it; closed → find the next monster (`Runner.PackSeek.cs`), how many depends on the plan; a DPS takes them as they come (`ClearsAsItGoes`). How close it is to
   opening is read in `Runner.Passage.cs`;
8. **unsticking**: a planned walk that stops jumps over a low obstacle (`JumpWhenStopped`) or is planned again round a solid one (`WatchWalk`); then `UpdateCombatStuck`, `Watchdog`, `WallGuard` (AntiStuck), `AreaStuck`, back-offs. With nothing left to fight nearby and the passage closed, `WalkToAnotherRoom` goes to a room not seen yet (`CairnGrid.NextRoom`). VBM found switched off again and again: back on at once and the player told (`Runner.Meddling.cs`). Two minutes around one spot with all of it refused: straight on past possible traps (`LastResort`).

## Who has control: VBM, the walker or AutoPalace

`Halt(reason, on)` (`Runner.Floor.cs`) is the switch. While **any** reason is on, VBM's AI is off and its
movement forbidden; AutoPalace walks (through vnavmesh) or acts itself. When the last reason is released, VBM
takes over again with the right preset. The overlay shows the reasons ("AutoPalace: atlas, next monster").

`SafeMoveTo` (`Runner.SafeNav.cs`) is how AutoPalace walks: it asks vnavmesh for a path, refuses paths through
possible traps, sleeping monsters or walls (`PathHitsWall`), and falls back step by step (another way round, the
fewest possible traps when healthy, back to VBM). `TrapRule` says how many: more of them when a walk is asked for with
`nothingElse`, nothing left to fight or do where we are. A path through a closed corridor is planned again room by room, by the
open doors (`RoomsOnTheWay`). The walker runs one query at a time: never queue background
pathfinding, it makes every real walk wait.

Both walkers answer to vnavmesh's calls (`Ipc/Navmesh.cs`). VBM asks vnavmesh for two more to draw the walls of a floor;
Mapping the Realm doesn't have them, so `Ipc/ObstacleMaps.cs` answers those from its walkable grid, in deep dungeons only.

## Dodging (`Runner.Dodge.cs`, `DodgeSpot.cs`)

VBM dodges what it knows. `DodgeDirectional` handles the casts the bestiary marks: get behind, get in, get out of a
blast, or hide from one that covers the room. `DodgeSpot` holds the geometry, without the game, and has the tests.

- **VBM standing in an area (`Runner.StepOut.cs`):** not for tanks. VBM may leave late on purpose, so we only take over
  once the walk out is due (`StepOutRule`), and keep still outside until it has landed.
- **How far:** the blast's radius from the game's own data plus a yalm; a guess only when the data has none.
- **Which way out:** the nearest spot in any direction with a clear ray, on the navmesh, past no possible trap.
  vnavmesh's own path to it is checked too: a detour or a path that stops short means a wall.
- **Sleeping monsters (`AmongQuiet`, `Runner.TurnBack.cs`):** a dodge takes the side without them when the cast leaves
  time for it. VBM's kiting backs up without looking: near a sleeper's reach we stop it and walk to a quiet spot still
  in range of the target, never farther from the open way out.
- **Hiding (`StepSearch`, `Runner.Cover.cs`):** a search in 2 y steps from where we stand, each checked with rays as wide
  as the character, until the first spot that is covered (a wall, with a yalm to spare on both sides) or out of the
  cast's range, within what we can run in the time left. Traps and sleeping monsters make a way dearer. Stopped on the
  way, it starts again from there. No cover in reach: we stay in the fight. A cast longer than 12 s (Lethargy makes them three times as long) is fought through until 12 s are left.
  The same search takes a walk (the way out, a coffer) round a wall that stopped it, or between the traps a Sight has shown.
- **Traps:** the possible spots come from Palantir. When it knows fewer than 120 for the territory, `TrapMap` adds those where
  players set one off in the shared recordings (`tools/trap-map.py`), and VBM gets them too (`TellVbmTraps`).
- **Closed corridors:** the walker's mesh leads through the corridors a floor doesn't have. `ClosedCorridors` knows where their
  walls stand from the rooms' open sides, and every distance `Game/Walls.cs` gives counts them.
- **Other walls nobody sees:** walking rays look for what stops the character (0x2000) or the
  sight (0x4000), hiding for the sight only. The navmesh leaves some out. A dodge
  that stops moving remembers the place and the heading (`RememberBump`) for the rest of the floor, and logs what is
  solid there.
- **When it can't work:** the invulnerability goes up in the last two seconds (`LastStand`), judged by the worst the
  cast has done (`LastStandRule`: a share of max HP is never made smaller by a defensive).
- **During a gaze:** the step that turns our back never ends in another monster's circle, line or cone, and we walk
  out of one that is on us, back still to the gaze. `AreaOf` reads the shapes from the game's own action data.
  A gaze known to be a cone (`GazeCone`) is left by its side at the start of the cast, and ignored from outside it.
- **Before a boss's push** (`BossPushes` in the profile): near the middle, where it throws us inside the arena and past no
  hazard. VBM only loses the movement and goes on attacking.

## Learning

- **Brain** (`brain.json`): per role and per set of ten floors, five play styles ("arms": Direct, Level,
  Clear, Pull 2, Pull 3) compete. Every floor's result (time, lowest HP, death) updates them. The run
  picks the safest proven arm; after a clean floor, at 80% HP or more, it may try a milder one with Thompson sampling. It also learns which monsters are
  dangerous, how hard casts hit (share of max HP), the emergency HP per set and the tank's pack size.
- **Bestiary**: community data about every monster (NecroLens, bundled; OfDungeonsDeep, downloaded weekly).
- **Telemetry** (`runs.jsonl`): every floor played, the history the brain learns from.
- **Fight recordings**: `FightRecorder` writes each floor's fights down (`FightRecording` is the format; hits taken and
  actions used come from `ActionResults`, a read-only hook on the game's action results), `FightSender` keeps them
  in `fights/` until the site has them. `tools/archive-recordings.py` moves them to disk and `tools/fight_recording.py` reads them.
  `tools/fight_hits.py` lists what lands, what takes the most HP and what kills, `tools/replay_hits.py` does it for this PC's VBM replays; `EchoAI` looks at every fight once a second and says how likely HP is to fall under 30% within ten seconds (`EchoModel` reads
  the trained trees, `EchoScore` counts how its warnings turn out). It only writes in the log and the overlay: nothing acts on it. The
  model and its training code aren't in this repository; a build without them has no EchoAI.
- **Community**: `CommunityReporter` sends floors anonymously to the site; `RunPresence` tells it a run is going on (the live counter); `CommunityKnowledge` downloads
  what several installations agree on (only ever adds caution, never overrides what this install saw).
- **Atlas**: `MapRecorder` records each floor's map (rooms, path, monsters, the Cairn) into the floor record;
  `Atlas` downloads the community's maps per territory and layout, for the lookout and the Cairn guess.

## Outside (`Runner.Outside.cs`)

Out of the hall, tomestones at their line: Knightshopper buys the saved list (`Runner.Tomestones.cs`, `Ipc/Knightshopper.cs`,
once per trip outside). Then teleport to Quarrymill, appraise hoard sacks (`Runner.Sacks.cs`), buy potions (`PotionShop`, `Runner.Shop.cs`), talk to the
captain, pick the save slot (title or practice), queue in. After a lost title run, `Runner.AfterDeath.cs`
follows the run plan (next job's gear set, or close the game / shut the PC down).

## Where to change what

| you want to change | look in |
|---|---|
| when a pomander is used | `PomanderPolicy.cs` (pure rules on a `PomanderContext`) |
| a boss's handling | `Runner.BossTactics.cs`, `Bosses.cs`; adds first or the boss: `Runner.Adds.cs`, `BossFinish.cs`; out from between Gudanna's tornado and the wall: `Runner.OpenSide.cs`, `OpenSideRule.cs`; the boss led out of its Douse puddle: `DouseRule.cs`; a tank's gauge kept for Ah Puch's adds: `Runner.WaveBurst.cs`, `WaveClock.cs`; what is kept for the Ecliptic Meteors of 80 and 180: the profile's `LastPhaseOf`, core `Runner.LastPhase.cs`, `LastPhaseRule.cs` |
| how monsters are picked and pulled | `Runner.PackSeek.cs`, `Runner.Aggro.cs`, `Runner.Focus.cs`, `LureRule.cs`, `Runner.LureSpot.cs` (stepping back to pull one out of a group); the Warrior's AoE while its weaponskills heal: `Runner.HealingAoE.cs`, `HealingAoERule.cs`; Heaven-on-High's creatures that give a buff: `Runner.Auspice.cs` |
| walking, traps, walls | `Runner.SafeNav.cs`, `Runner.WallGuard.cs`, `Walls.cs`, `Runner.Landmine.cs` |
| getting unstuck | `Runner.CombatStuck.cs`, `Runner.WallGuard.cs`, `Watchdog` in `Runner.Floor.cs` |
| defensives | `Runner.TankMits.cs`, `Runner.LastStand.cs`, `Runner.Bloodbath.cs` + `BloodbathRule.cs`, `Runner.RangedKit.cs`, `Runner.SoftenHits.cs` + `SoftenRule.cs` (Arm's Length, Feint, Dismantle) |
| monsters never to wake | `Runner.KeepClear.cs`, `KeepClearRule.cs` |
| magicite, demiclones, incense | `Runner.Stones.cs`, each plugin's `MagicitePolicy`, `DemiclonePolicy`, `IncensePolicy` |
| the last floor, walked to its exit | `Runner.LastFloor.cs`, `SetEnd.cs` |
| recovery and healing | `RecoveryRule.cs`, `HoldForRecovery`, `SelfHeal` in `Runner.Floor.cs` |
| what the brain learns | `Brain.cs` (`Learn`, `Reward`, `Choose`, `ChooseGuarded`) |
| the overlay | `Windows/StatusOverlay.cs`, widgets in `UI/Theme.cs` |
| the cinematic camera | `Cinema/`: `ShotRule` picks and places the shots, `CinemaCamera` moves the picture only while a frame is drawn, `CinemaHud` hides the windows |

## Files it keeps (pluginConfigs/AutoPalace)

`config.json` (settings, the title run's state), `brain.json`, `runs.jsonl`, `community.json`, `atlas/<territory>.json`,
`bestiary/`, `autopalace.log` and `autopalace-debug.log`, `reported.txt`, `resume.flag` (set from outside: pick the run
back up after the next reload).

## Tests

`dotnet test tests/AutoPalace.Tests` runs the unit tests for the pure logic, no game needed (Dalamud's dlls from the
local dev folder are enough). `PomanderPolicyTests` pins each pomander rule to a situation: a failing test means a rule
changed. If that was on purpose, update the test; if not, fix the rule. Game reads stay in the `Runner`, which fills the
`PomanderContext`; the policy itself never touches the game.
