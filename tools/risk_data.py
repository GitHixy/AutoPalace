"""Turns the fight recordings into examples for the risk model: a line per second of fight, what it looked like and what came next.

    python tools/risk_data.py <out.npz>
"""
import collections, glob, json, math, os, sys, zipfile
from concurrent.futures import ProcessPoolExecutor
import numpy as np
import fight_recording
from archive_common import RECORDINGS

AHEAD = 10.0  # seconds looked ahead
LOW = 0.3     # HP that counts as danger
ROLES = {**dict.fromkeys(("PLD", "WAR", "DRK", "GNB", "GLA", "MRD"), 0), **dict.fromkeys(("MNK", "DRG", "NIN", "SAM", "RPR", "VPR", "PGL", "LNC", "ROG"), 1),
         **dict.fromkeys(("BRD", "MCH", "DNC", "ARC"), 2), **dict.fromkeys(("BLM", "SMN", "RDM", "PCT", "THM", "ACN"), 3)}  # healers: 4
FEATURES = ["hp", "lost_3s", "lost_8s", "on_us", "their_hp", "seconds_in_fight", "casts_near", "idle_near", "floor_share", "orthos", "role", "max_hp",
            "statuses", "boss"]


def examples(events, floor, plugin, job, max_hp):
    """(features, ids of the monsters on us, danger ahead) for each second we fight with more than LOW HP."""
    ours = [(e[0], e[3]) for e in events if e[1] == "hp" and e[2] == 0]
    if any(e[1] == "dead" and e[2] == 0 for e in events) and ours[-1][1] > 0:
        ours.append((next(e[0] for e in events if e[1] == "dead" and e[2] == 0), 0.0))
    times, values = np.array([t for t, _ in ours]), np.array([v for _, v in ours])
    names, where, hp = {}, {}, collections.defaultdict(lambda: 1.0)
    on_us, casting, dead, statuses, enemies = set(), set(), set(), set(), set()
    fighting, since, at, out = False, 0.0, 0, []

    def ours_at(t):
        i = np.searchsorted(times, t, side="right") - 1
        return values[i] if i >= 0 else 1.0

    second = 1.0
    end = events[-1][0]
    while second < end:
        while at < len(events) and events[at][0] <= second:
            e = events[at]
            at += 1
            kind, who = e[1], e[2]
            if kind == "move": where[who] = e[3:5]
            elif kind == "actor":
                names[who] = e[4]
                if e[3] == 5: enemies.add(who)
            elif kind == "hp": hp[who] = e[3]
            elif kind == "on_us": (on_us.add if e[3] else on_us.discard)(who)
            elif kind == "cast" and who: casting.add(who)
            elif kind == "cast_end": casting.discard(who)
            elif kind == "dead": dead.add(who); on_us.discard(who)
            elif kind == "status_on": statuses.add(e[3])
            elif kind == "status_off": statuses.discard(e[3])
            elif kind == "combat":
                fighting = e[3]
                since = e[0]
        now = ours_at(second)
        if fighting and now > LOW and 0 in where:
            near = [w for w in enemies - dead if w in where and math.dist(where[w], where[0]) < 20]
            ahead = values[(times > second) & (times <= second + AHEAD)]
            out.append(([now, ours_at(second - 3) - now, ours_at(second - 8) - now, len(on_us), sum(hp[w] for w in on_us), second - since,
                         sum(w in casting for w in near), sum(w not in on_us for w in near), floor / (100 if plugin == "autoorthos" else 200),
                         plugin == "autoorthos", ROLES.get(job, 4), max_hp / 1e5, len(statuses), floor % 10 == 0 or (plugin == "autoorthos" and floor == 99)],
                        tuple(names[w] for w in on_us if w in names), bool(len(ahead) and ahead.min() < LOW)))
        second += 1.0
    return out


def one_file(path):
    rows, monsters, danger, who, floors, bad = [], [], [], [], [], 0
    with zipfile.ZipFile(path) as z:
        for line in z.read("index.jsonl").splitlines():
            info = json.loads(line)
            try:
                _, max_hp, events = fight_recording.read(z.read(f"{info['id']}.ddf"))
                found = examples(events, info["floor"], info["plugin"], info["job"], max_hp)
            except (ValueError, IndexError, KeyError, StopIteration) as e:
                bad += 1
                continue
            for x, m, y in found:
                rows.append(x); monsters.append(" ".join(map(str, m))); danger.append(y); who.append(info["install_id"]); floors.append(info["id"])
    return rows, monsters, danger, who, floors, bad


def main():
    files = glob.glob(os.path.join(RECORDINGS, "*", "*.zip"))
    parts = []
    with ProcessPoolExecutor(4) as pool:
        parts = list(pool.map(one_file, files))
    rows, monsters, danger, who, floors = (sum((p[i] for p in parts), []) for i in range(5))
    np.savez_compressed(sys.argv[1], x=np.array(rows, dtype=np.float32), monsters=np.array(monsters), y=np.array(danger), who=np.array(who),
                        floor=np.array(floors), features=np.array(FEATURES))
    print(f"{len(rows)} seconds of fight from {len(set(floors))} floors and {len(set(who))} installations, {sum(danger)} before danger "
          f"({np.mean(danger):.1%}); {sum(p[5] for p in parts)} recordings unreadable")


if __name__ == "__main__":
    main()
