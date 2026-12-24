"""Builds the core's trap map from the archived fight recordings: the spots where players set off a trap.

    python tools/trap-map.py    writes ../DeepDungeonCore/data/trap-spots.json

For players whose Palantir has no shared map. Run it again before a release: every day of recordings adds spots.
"""
import collections, glob, json, math, os, zipfile
from concurrent.futures import ProcessPoolExecutor

import fight_recording as fr

ARCHIVE = r"E:\Deep Dungeon Data\recordings"
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "DeepDungeonCore", "data", "trap-spots.json")
TRAP = 5042  # the name id of the invisible actor a trap goes off from
EFFECTS = {439, 3502, 620, 546}  # Toad, Owlet, Pacification, Enervation


def traps(job):
    """(territory, recording, spot, certain): certain when it did what only a trap does, not just damage."""
    name, data = job
    try:
        territory, max_hp, events = fr.read(data)
    except ValueError:
        return []
    found = []
    for trap in (e for e in events if e[1] == "actor" and e[4] == TRAP):
        at, who = trap[0], trap[2]
        spot = next((e[3:5] for e in events if e[1] == "move" and e[2] == who and e[0] >= at - 0.1), None)
        if spot is None:
            continue
        effect = any(e[1] == "status_on" and e[2] == 0 and e[3] in EFFECTS and at - 0.2 <= e[0] <= at + 2 for e in events)
        arrived = {e[2] for e in events if e[1] == "actor" and e[4] != TRAP and at <= e[0] <= at + 1}
        summoned = sum(e[1] == "on_us" and e[3] and e[2] in arrived and e[0] <= at + 1.5 for e in events)
        before = next((e[3] for e in reversed(events) if e[1] == "hp" and e[2] == 0 and e[0] <= at), 1)
        after = min((e[3] for e in events if e[1] == "hp" and e[2] == 0 and at <= e[0] <= at + 2.5), default=1)
        if effect or summoned >= 2 or before - after > 0.4:
            found.append((territory, name, spot, effect or summoned >= 2))
    return found


def main():
    jobs = []
    for path in glob.glob(os.path.join(ARCHIVE, "*", "*.zip")):
        jobs += [(os.path.basename(os.path.dirname(path)) + name, data) for name, data in fr.open_all(path)]
    groups = collections.defaultdict(list)
    with ProcessPoolExecutor(6) as pool:
        for found in pool.map(traps, jobs, chunksize=40):
            for territory, name, spot, certain in found:
                near = next((g for g in groups[territory] if math.dist(g[0][1], spot) < 0.5), None)
                if near is None:
                    groups[territory].append(near := [])
                near.append((name, spot, certain))
    # A big loss of HP alone may be anything: twice on the same spot is a landmine.
    spots = {str(t): sorted(g[0][1] for g in groups[t] if any(c for _, _, c in g) or len({n for n, _, _ in g}) > 1) for t in sorted(groups)}
    spots = {t: s for t, s in spots.items() if s}
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("{\n" + ",\n".join(f'  "{t}": {json.dumps(s)}' for t, s in spots.items()) + "\n}\n")
    print(f"{len(jobs)} recordings, {sum(map(len, spots.values()))} trap spots: " + ", ".join(f"{t} {len(s)}" for t, s in spots.items()))


if __name__ == "__main__":
    main()
