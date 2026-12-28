<p align="center">
  <img src="icon.png" alt="AutoPalace" width="128" height="128">
</p>

# AutoPalace

**Press Start. Climb the Palace of the Dead alone, floor 1 to 200.**

A [Dalamud](https://github.com/goatcorp/Dalamud) plugin for Final Fantasy XIV that plays the Palace of the Dead solo, start to finish: it travels to Quarrymill, works through the captain's menus and save slots, explores every floor, fights every boss, uses pomanders and comes back for the next set, all the way to the solo titles *Lonely Explorer* (floor 100) and *The Necromancer* (floor 200).

[![Website](https://img.shields.io/badge/Website-githixypluginffxiv.vercel.app-D6B068?logo=googlechrome&logoColor=white)](https://githixypluginffxiv.vercel.app)
[![Patreon](https://img.shields.io/badge/Patreon-Support%20me-FF424D?logo=patreon&logoColor=white)](https://www.patreon.com/GitHixy)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?logo=discord&logoColor=white)](https://discord.gg/9kjUjWDBkJ)

[![License](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)
![Dalamud API](https://img.shields.io/badge/Dalamud%20API-15-6FB8E0)
![Version](https://img.shields.io/badge/version-0.1.0-D6B068)

> [!IMPORTANT]
> **AutoPalace plays the game for you.** That's against the game's terms of service, which is why it lives only in a custom repository and will never be on the official one. Use it at your own risk.

---

## What it needs

| Plugin | Why |
| --- | --- |
| **BossMod (VBM)** | Fights, dodges and explores each floor. AutoPalace builds an *AutoPalace* rotation preset from VBM's defaults for every job, its role AI and its Deep Dungeon AI, and sets up its Auto-DeepDungeon module floor by floor. |
| **Mapping the Realm** (2.0 or later) | Walks to the captain in Quarrymill, around boss arenas, and every route AutoPalace plans on the floors. It takes the place of vnavmesh: turn that one off. If you only have vnavmesh, that still works. Repository: `https://love.puni.sh/ment.json` |
| **Palantir** | Known trap locations, so VBM and the bot's own walks steer around them. |

AutoPalace checks all of this for you: after login it tells you what's missing, the Run tab opens the plugin installer on it (or copies its repository URL), Start stays disabled until the required ones answer, and a run stops safely if one of them goes away. It also warns about plugins that would fight it (RotationSolver, Wrath Combo's auto-rotation, AutoDuty, Pandora's Box coffer features), and won't start with BossModReborn loaded: its December 2026 update removed its rotations, so only VBM is supported.

**Sustaining Potions** are bought automatically: when they run low, AutoPalace trades Gelmorran Potsherds for them at the vendor next to the captain (found from the game's data, so it works in every client language).

## How it plays

**The campaign.** Your two save slots belong to AutoPalace, and each can hold a job's title run. A run goes from floor 1 to 200, with the aetherpool growing on the way. Start on another job and the saved run stays in its slot while the new one begins in the other; go back to the first job and it carries on. AutoPalace asks before it resets a slot.

**The brain.** Every floor is recorded: how long it took, how low HP went, who we fought, which pomanders were used, whether we were knocked out. For each set of ten floors and each role, five play styles compete, from *Careful* (straight for the exit) to *Pull three at a time*:

- it plays the style that has proven **safest** there (best lower confidence bound);
- after a floor that went well, at 80% HP or more, it may **try** a faster one (Thompson sampling), never one that has knocked us out on those floors, and past floor 50 none that pulls two or three at a time;
- it remembers **monsters that hurt** and plays carefully, with Steel and Strength ready, when one is around;
- it tunes its own **panic threshold** per set of floors: earlier after a close call, a little later after a clean streak.

Everything stays in the plugin's config folder (`brain.json`, `runs.jsonl`).

**Pomanders.** Raising, Steel and Strength before bosses; Sight and Safety past floor 100; Flight on deep floors, or a spare one; Affluence, Fortune and Intuition for coffers and the Accursed Hoard; Serenity against bad enchantments, Purity against pox; Witching, Steel, Lust and Rage when HP drops below the panic line. A full stack is always used before it could waste a coffer.

**Safety nets.** A watchdog that gets the character moving again when it stalls, a 60-minute budget per set that switches to *exit first* when it falls behind, retries for the captain's menus, and the way out of any duty if something goes wrong.

## Commands

| Command | Does |
| --- | --- |
| `/autopalace` or `/apal` | Open the window |
| `/autopalace start` · `stop` | Start or stop |
| `/autopalace finish` | Stop once the current set is over |
| `/autopalace status` | Print what it's doing |

## Progress log

`progress/progress.json` is what the [website](https://githixypluginffxiv.vercel.app/plugins/autopalace) shows under "The climb so far": floors played per job and per set, deaths, risky monsters, the hardest hits measured and the improvements in `progress/improvements.json`. Run `python tools/export-progress.py` before a push to refresh it from the local brain; it carries no character, world or account data.

## Cinematic camera

Pick a key in Settings, *BossMod and feedback*, and press it during a run to watch the bot as a film: the camera cuts from shot to shot, the interface goes away, and what stays is the numbers of the fight, your HP and the target's, and a panel with what the bot is doing. Press it again to go back; it also ends with the run. With the same key in more than one of the plugins, only the one playing answers. Only the picture changes; the bot plays on as it would. [HitSpark](https://github.com/GitHixy/HitSpark)'s numbers stay visible too, from its version 0.10.1.

## Anonymous stats

By default the plugin sends each floor it plays to the plugin site: job, floor, time, lowest HP, kills, whether it died and to what, the pomanders used, the aetherpool, how many trap spots Palantir knows, which of a fixed list of plugins that could get in the way are loaded (no others), and the plugin version. While a run is going it also says so every 2 minutes, for the site's live counter. A random id made on first run tells installations apart. With each floor goes a recording of its fights, about 6 KB: where you and the monsters stood, what was cast, HP, the effects on you, the hits you took, the skills and items you used, what you held and what the plugin chose to do. The recordings also train EchoAI, the plugin's own model: it runs on your PC and watches every fight for danger. When it warns, a tank's short defensive and a spare instant potion go in sooner. It also follows the monsters that walk about, and moves a fight off the path of one that is coming; it'll be trusted with more once it has learned enough. No other player is ever in it. Your character name, world and chat are never sent. The site adds everything up into community records and the bot's fixes come from them. Turn it all off in Settings with "Share anonymous stats", or only the recordings with "Share fight recordings". "Report a bug" sends what you write there, with the plugin's log if you leave it on, only when you press Send.

## Building

```
dotnet build -c Release
```

Needs the .NET 10 SDK and Dalamud's dev files in `%AppData%\XIVLauncher\addon\Hooks\dev`. Releases are built by GitHub Actions when the version in `AutoPalace.csproj` changes.

## License

GPL-3.0. See [LICENSE](LICENSE). EchoAI's trained model, shipped inside the releases, is not covered by it: all rights reserved, and GitHixy permits distributing it with the plugin.
