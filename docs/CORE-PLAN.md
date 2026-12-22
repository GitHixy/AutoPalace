# Shared core for the deep dungeon plugins

AutoPalace (Palace of the Dead), AutoOrthos (Eureka Orthos), AutoHeaven (Heaven-on-High) and AutoPilgrim
(Pilgrim's Traverse) share one core. A fix to the core reaches every plugin. Each plugin stays its own repo,
custom repo entry, site page and data set.

## Layout

```
GitHixy/DeepDungeonCore   DeepCore.csproj: everything that works in any deep dungeon
GitHixy/AutoPalace        AutoPalace.csproj + PotD profile; core as a git submodule in core/
GitHixy/AutoOrthos        same, EO profile
...
```

A plugin's csproj references `..\DeepDungeonCore\DeepCore.csproj` when that sibling folder exists (local work:
one edit, every plugin builds against it) and `core\DeepCore.csproj` otherwise (CI, from the submodule). Each
plugin ships its own DeepCore.dll; Dalamud loads every plugin in its own load context, so copies don't clash.
A push to the core's main bumps the submodule in each plugin repo (workflow); a plugin releases when its own
version changes, as today.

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
- Known: the start-floor menu is written in words ("Floor fifty-one."), so the shortcut check by number never
  matches. Harmless while title runs start from 1; the profile needs the words before a plugin uses the shortcut.
