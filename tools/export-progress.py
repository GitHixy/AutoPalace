"""Writes progress/progress.json: what AutoPalace has played and learned, for the website.

Reads the local brain, run log and config from Dalamud's pluginConfigs/AutoPalace folder,
plus the hand-written progress/improvements.json. Run it before a push; the site reads the
file from GitHub, so it updates by itself. Nothing personal goes in: no character, world or
account, only floors, monsters, attacks and outcomes.

    python tools/export-progress.py [--data <pluginConfigs/AutoPalace folder>]
"""

import argparse
import json
import os
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DEFAULT_DATA = Path(os.environ.get("APPDATA", "")) / "XIVLauncher" / "pluginConfigs" / "AutoPalace"
ARM_NAMES = {"careful": "Careful", "steady": "Steady", "hunter": "Hunter", "pull2": "Pull two", "pull3": "Pull three"}


def load_json(path, default):
    try:
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError):
        return default


def load_runs(path):
    runs = []
    try:
        for line in path.read_text(encoding="utf-8-sig").splitlines():
            if line.strip():
                try:
                    runs.append(json.loads(line))
                except ValueError:
                    pass
    except OSError:
        pass
    return runs


def bracket_of(floor):
    return (floor - 1) // 10


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--data", type=Path, default=DEFAULT_DATA)
    ap.add_argument("--out", type=Path, default=ROOT / "progress" / "progress.json")
    args = ap.parse_args()

    brain = load_json(args.data / "brain.json", {})
    config = load_json(args.data / "config.json", {})
    runs = load_runs(args.data / "runs.jsonl")
    improvements = load_json(ROOT / "progress" / "improvements.json", [])
    title = config.get("TitleRun") or {}

    # Floors, grouped by set of ten.
    sets = defaultdict(lambda: {"plays": 0, "deaths": 0, "timeouts": 0, "seconds": 0.0, "minHp": 0.0})
    deaths = []
    for r in runs:
        f = r.get("Floor") or 0
        if f <= 0:
            continue
        s = sets[bracket_of(f)]
        s["plays"] += 1
        s["seconds"] += r.get("Seconds") or 0
        s["minHp"] += r.get("MinHp") or 0
        if r.get("TimedOut"):
            s["timeouts"] += 1
        elif r.get("Died"):
            s["deaths"] += 1
            deaths.append({"date": (r.get("Time") or "")[:10], "floor": f, "kind": r.get("Kind"),
                           "job": r.get("Job"), "killedBy": r.get("KilledBy") or "unknown"})
    tuning = brain.get("Tuning") or {}
    set_rows = []
    for b in sorted(sets):
        s = sets[b]
        n = s["plays"]
        t = tuning.get(str(b)) or {}
        set_rows.append({
            "from": b * 10 + 1, "to": b * 10 + 10, "plays": n, "deaths": s["deaths"], "timeouts": s["timeouts"],
            "avgSeconds": round(s["seconds"] / n, 1), "avgLowestHp": round(s["minHp"] / n, 3),
            "emergencyHp": round(t["EmergencyHp"], 2) if "EmergencyHp" in t else None,
        })

    # Favourite way to play each set (most played arm, any role).
    arms = defaultdict(lambda: defaultdict(float))
    for key, per_arm in (brain.get("Arms") or {}).items():
        b = key.split(":")[-1]
        for arm, st in per_arm.items():
            arms[b][arm] += st.get("N", 0)
    for row in set_rows:
        a = arms.get(str(bracket_of(row["from"])))
        if a:
            best = max(a, key=a.get)
            row["favouriteStyle"] = ARM_NAMES.get(best, best)

    # Monsters: risky first. Same rule as the plugin: any kill, or low HP on average.
    # The same monster can have several ids (one per floor set): merge them by name.
    # Ids met on the same deepest floor are one monster in one fight (a boss and its copy): keep the biggest.
    same_fight = {}
    for m in (brain.get("Mobs") or {}).values():
        key = (m.get("Name") or "?", m.get("MaxFloor") or 0)
        if key not in same_fight or (m.get("Encounters") or 0) > (same_fight[key].get("Encounters") or 0):
            same_fight[key] = m
    by_name = defaultdict(lambda: {"enc": 0, "kills": 0, "sumHp": 0.0, "floor": 0})
    for (name, _), m in same_fight.items():
        t = by_name[name]
        t["enc"] += m.get("Encounters") or 0
        t["kills"] += m.get("Deaths") or 0
        t["sumHp"] += m.get("SumMinHp") or 0
        t["floor"] = max(t["floor"], m.get("MaxFloor") or 0)
    mobs = []
    for name, t in by_name.items():
        enc = t["enc"]
        if not enc:
            continue
        avg = t["sumHp"] / enc
        mobs.append({"name": name, "encounters": enc, "kills": t["kills"], "avgLowestHp": round(avg, 3),
                     "deepestFloor": t["floor"], "risky": t["kills"] > 0 or (enc >= 2 and avg < 0.4)})
    mobs.sort(key=lambda m: (not m["risky"], -m["kills"], m["avgLowestHp"]))

    # Attacks: biggest share of HP taken, measured in game.
    hits = []
    for name, h in (brain.get("Hits") or {}).items():
        c = h.get("Count") or 0
        if c and (h.get("Max") or 0) >= 0.05:
            hits.append({"name": name, "seen": c, "worst": round(h["Max"], 3), "average": round(h["Sum"] / c, 3)})
    hits.sort(key=lambda h: -h["worst"])

    # Jobs trained so far, and how many floors each one has played.
    jobs = defaultdict(lambda: {"floors": 0, "titleFloors": 0, "deaths": 0, "deepest": 0, "seconds": 0.0, "role": None})
    for r in runs:
        if not r.get("Job") or not r.get("Floor"):
            continue
        j = jobs[r["Job"]]
        j["floors"] += 1
        j["titleFloors"] += r.get("Kind") == "title"
        j["deaths"] += bool(r.get("Died")) and not r.get("TimedOut")
        j["deepest"] = max(j["deepest"], r["Floor"])
        j["seconds"] += r.get("Seconds") or 0
        j["role"] = r.get("Role") or j["role"]
    job_rows = sorted(({"job": k, "role": v["role"], "floors": v["floors"], "titleFloors": v["titleFloors"],
                        "deaths": v["deaths"], "deepestFloor": v["deepest"], "hoursPlayed": round(v["seconds"] / 3600, 1)}
                       for k, v in jobs.items()), key=lambda j: -j["floors"])

    title_runs = [r for r in runs if r.get("Kind") == "title"]
    out = {
        "updated": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "summary": {
            "floorsPlayed": len(runs),
            "titleFloorsPlayed": len(title_runs),
            "deaths": len(deaths),
            "deepestFloor": max([r.get("Floor") or 0 for r in runs] + [title.get("BestFloor") or 0]),
            "monstersKnown": len(mobs),
            "riskyMonsters": sum(m["risky"] for m in mobs),
            "attacksMeasured": len(hits),
            "jobs": sorted({r["Job"] for r in runs if r.get("Job")}),
        },
        "titleRun": {
            "active": bool(title.get("Active")),
            "attempt": title.get("Attempts") or 0,
            "nextFloor": title.get("NextFloor") or 1,
            "bestFloor": title.get("BestFloor") or 0,
            "goal": 200,
        },
        "jobs": job_rows,
        "sets": set_rows,
        "deaths": deaths[-25:][::-1],
        "monsters": mobs[:40],
        "attacks": hits[:25],
        "improvements": improvements,
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(out, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    s = out["summary"]
    print(f"Wrote {args.out}: {s['floorsPlayed']} floors, {s['deaths']} deaths, {s['riskyMonsters']} risky monsters, {s['attacksMeasured']} attacks")


if __name__ == "__main__":
    main()
