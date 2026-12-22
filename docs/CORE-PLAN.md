# Shared core for the deep dungeon plugins

AutoPalace (Palace of the Dead), AutoOrthos (Eureka Orthos), AutoHeaven (Heaven-on-High) and AutoPilgrim
(Pilgrim's Traverse) share one core. A fix to the core reaches every plugin. Each plugin stays its own repo,
custom repo entry, site page and data set.

## Layout

```
GitHixy/DeepDungeonCore   src/: everything that works in any deep dungeon (shared source, DeepCore.props)
GitHixy/AutoPalace        AutoPalace.csproj + PotD profile and content; core as a git submodule in core/
GitHixy/AutoOrthos        same, EO profile and content
...
```

The core is shared **source**, not a DLL: `Runner` is one partial class over many files, and a partial class
can't span assemblies. Each plugin imports `DeepCore.props`, which compiles the core's files into the plugin
together with its own. The plugin side provides the dungeon's hooks as partial methods with a body required
(C# 9), so a plugin that misses one doesn't build.

The props come from `..\DeepDungeonCore` when that sibling folder exists (local work: one edit, every plugin
builds against it) and from `core\` otherwise (CI, from the submodule). A push to the core's main bumps the
submodule in each plugin repo (workflow); a plugin releases when its own version changes, as today.

## What goes where

| core | profile (per dungeon) |
|---|---|
| VBM, vnavmesh, Palace Pal IPC | territories, floor sets, save-slot menus, entry NPC and its menus |
| walking, traps, walls, anti-stuck | the exit object (Cairn, Beacon of Passage...), how it opens |
| pulls, focus, dodges, gazes, defensives, last stand | items: pomanders, magicite, demiclones..., and the rules for them |
| potions and recovery (item id from the profile) | potion item and how it's bought |
| learning brain, bestiary, atlas, map recorder, trap map | bosses: big hits, tactics, adds |
| overlay widgets, theme, diagnostics log, community reporting | dungeon-specific badges, the plugin's own changelog |

## Phases

1. **Profile inside AutoPalace.** Every Palace-specific value and rule behind an `IDungeonProfile`, PotD the only
   one. No behaviour change: the tests and an in-game set before it ships.
2. **Core repo.** Move the profile-free code to DeepDungeonCore in batches, AutoPalace building against it. Each
   batch: build, tests, an in-game floor run, then release AutoPalace.
3. **AutoOrthos.** EO profile from Maygi's EO 1-100 handbook and Icy Veins: pomanders and protomanders,
   demiclones, Beacon of Passage, Orthos potions, bosses 10-99 (VBM has all ten), the Orthos aetherpool. Repo,
   custom repo entry, devPlugins test, site tables and page, rankings webhook.
4. **Community trap map** (core). Traps stepped on and revealed by Sight, per territory and layout, aggregated on
   the site, downloaded by every plugin. Pilgrim's Traverse needs it (no Palace Pal data there); elsewhere it adds
   to Palace Pal.
5. **AutoHeaven**, then **AutoPilgrim**, the same way.

## Status

- 2026-12-22: plan agreed; names, order and webhooks decided. Phase 1 starting.
- 2026-12-22: phase 1, data: `Dungeons/IDungeonProfile.cs`, `PalaceProfile.cs` hold the places, objects, potion,
  floors, bosses, items (sheet rows and names), shortcut floor and the plugin's identity (name, site api, repo).
  Next: the in-game check of these, then phase 2 (core repo, files moved in batches, hooks where core code
  reaches into Palace content).
- 2026-12-22: phase 2: GitHixy/DeepDungeonCore created (core/ submodule, DeepCore.props, release workflow checks
  out submodules). Batch 1 (game access, IPC, services, theme, generic windows, learning) and batch 2 (the
  runner's generic parts) moved, proven by `tools/same-code.sh` (decompiled, every line identical).
- Palace content still inside core files, to turn into profile hooks in phase 3: the `RageFreely` call and
  `RageForTime` (Runner.Floor), the Lust check (Runner.StatPotion), Ixtab/Ah Puch in the Tornado rule (Runner.Hits),
  the deadly-cast names (Runner.LastStand), `CairnGrid` (Runner.Atlas), pomander numbering (Runner.Overcap),
  Quarrymill text, sacks and shop (Runner.Outside), the NecroLens resource name (Bestiary).
- 2026-12-22: the plugin's name in core text (log tag and file names, windows, update notice, chat) comes from the
  profile: unchanged for AutoPalace.
- 2026-12-22: 0.3.106 released, the first AutoPalace built on the core (CI built it from the submodule, same 221
  types as the local build). In game since floor 121 with no errors. Phase 2 done; phase 3 (AutoOrthos) next.
- 2026-12-22: phase 3 started. Core batch 3 (plugin entry, configuration, campaign, windows, guide, pomander
  context, changelog machinery; same code), then the dungeon contract (`Runner.Contract.cs`) and profile hooks:
  boss and deep floors, level cap, goals, potions and their shop (CustomTalk vendors too), text, items (Pomander
  enum with Orthos's and Pilgrim's Traverse's own), transformations, data key, commands and window ids.
  GitHixy/AutoOrthos created (profile from the game's sheets and VBM, protomander rules, Dread Beast Storms, tests),
  commit webhook copied, in devPlugins for the first in-game test. Not released, no custom repo entry or site
  routes yet (its reports wait locally until the site has api/autoorthos).
- Still Palace-only inside the core, harmless elsewhere: Ixtab/Ah Puch in the Tornado rule, the Final Sting
  floors past 100, the landmine floors 171-179, the Lust wait in StatPotion.
- Known (fixed in the contract work): the start-floor menu is written in words ("Floor fifty-one."), so the shortcut check by number never
  matches. Harmless while title runs start from 1; the profile needs the words before a plugin uses the shortcut.
