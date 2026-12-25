"""Builds the players' trap map: the traps a Pomander of Sight showed (floor reports) and the ones set off (recordings).

    python tools/trap-map.py           writes ../DeepDungeonCore/data/trap-spots.json and the site's deep_dungeon_trap_spots
    python tools/trap-map.py --site    the site's only (archive-floors.py runs it: the floors it empties held traps)

The file ships with the plugins; the site adds what the reports since then showed and serves it to every installation.
"""
import collections, glob, gzip, json, math, os, sys
from concurrent.futures import ProcessPoolExecutor

import psycopg2
from psycopg2.extras import execute_values

import fight_recording as fr
from archive_common import database_url

ARCHIVE = r"E:\Deep Dungeon Data\recordings"
FLOORS = r"E:\Deep Dungeon Data\floors"
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "DeepDungeonCore", "data", "trap-spots.json")
TRAP = 5042  # the name id of the invisible actor a trap goes off from
# The trap objects of every deep dungeon, as Sight shows them (each profile's TrapObjects).
SHOWN = {2007182, 2007183, 2007184, 2007185, 2007186, 2009504, 2013284, 2014939}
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


def revealed(name, floor_map):
    """The traps a floor's report saw."""
    return [(floor_map["t"], name, (x, z), True) for base, x, z in floor_map.get("o") or [] if base in SHOWN]


def reports(db):
    """Every floor's map: the archived ones from disk, the rest from the site."""
    for path in glob.glob(os.path.join(FLOORS, "*", "*.jsonl.gz")):
        with gzip.open(path, "rt", encoding="utf-8") as f:
            for line in f:
                row = json.loads(line)
                if row.get("map"):
                    yield f"{os.path.basename(os.path.dirname(path))}{row['id']}", row["map"]
    cur = db.cursor()
    cur.execute("select table_name from information_schema.tables where table_schema = 'public' and table_name like 'auto%%\\_floors'")
    for (table,) in cur.fetchall():
        cur.execute(f"select id, map from {table} where map is not null and map->>'t' is not null")
        for row_id, floor_map in cur:
            yield f"{table}{row_id}", floor_map


def main():
    db = psycopg2.connect(database_url(), connect_timeout=20)
    groups = collections.defaultdict(list)

    def add(found):
        for territory, name, spot, certain in found:
            near = next((g for g in groups[territory] if math.dist(g[0][1], spot) < 1), None)
            if near is None:
                groups[territory].append(near := [])
            near.append((name, spot, certain))

    for name, floor_map in reports(db):
        add(revealed(name, floor_map))
    shown = {t: len(g) for t, g in groups.items()}
    jobs = []
    for path in glob.glob(os.path.join(ARCHIVE, "*", "*.zip")):
        jobs += [(os.path.basename(os.path.dirname(path)) + name, data) for name, data in fr.open_all(path)]
    with ProcessPoolExecutor(6) as pool:
        for found in pool.map(traps, jobs, chunksize=40):
            add(found)
    # A big loss of HP alone may be anything: twice on the same spot is a landmine.
    spots = {str(t): sorted(g[0][1] for g in groups[t] if any(c for _, _, c in g) or len({n for n, _, _ in g}) > 1) for t in sorted(groups)}
    spots = {t: s for t, s in spots.items() if s}
    if "--site" not in sys.argv:
        with open(OUT, "w", encoding="utf-8", newline="\n") as f:
            f.write("{\n" + ",\n".join(f'  "{t}": {json.dumps(s)}' for t, s in spots.items()) + "\n}\n")
    cur = db.cursor()
    cur.execute("delete from deep_dungeon_trap_spots")
    execute_values(cur, "insert into deep_dungeon_trap_spots (t, x, z) values %s on conflict do nothing",
                   [(int(t), x, z) for t, s in spots.items() for x, z in s])
    db.commit()
    print(f"{len(jobs)} recordings, {sum(map(len, spots.values()))} trap spots (shown by Sight alone): "
          + ", ".join(f"{t} {len(s)} ({shown.get(int(t), 0)})" for t, s in spots.items()))


if __name__ == "__main__":
    main()
