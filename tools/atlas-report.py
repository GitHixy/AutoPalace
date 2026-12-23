"""Atlas phase 2: what the recorded floor maps (autopalace_floors.map) say about how floors are built.

Reads the database and the archive on disk. Prints, per territory:
how often room corridors repeat for a layout, the Cairn's spots, and how often monsters stand on known spawn points.
"""
import collections, glob, gzip, itertools, json, math, os
import psycopg2
from archive_common import FLOORS, database_url

cur = psycopg2.connect(database_url()).cursor()
cur.execute("select floor, map from autopalace_floors where map is not null")
rows = cur.fetchall()
# The floors no longer whole on the database (archive-floors.py).
for path in glob.glob(os.path.join(FLOORS, "autopalace", "*.jsonl.gz")):
    with gzip.open(path, "rt", encoding="utf-8") as f:
        rows += [(r["floor"], r["map"]) for r in map(json.loads, f) if r["map"]]
CAIRN = 2007188


def clusters(pts, rad):
    out = []
    for p in pts:
        for q in out:
            if math.dist(p, q[0]) < rad:
                q[1] += 1
                break
        else:
            out.append([p, 1])
    return out


print(f"{len(rows)} floor maps")
by_layout = collections.defaultdict(list)
for _, m in rows:
    if len(m.get("r", [])) == 25:
        by_layout[(m["t"], m["l"])].append(m["r"])
same = diff = 0
for rs in by_layout.values():
    for a, b in itertools.combinations(rs, 2):
        for i in range(25):
            if a[i] & 128 and b[i] & 128:
                if a[i] & 15 == b[i] & 15:
                    same += 1
                else:
                    diff += 1
print(f"corridors, same territory+layout, rooms seen in both: same {same}, different {diff}")

cairns = collections.defaultdict(list)
mobs = collections.defaultdict(list)
for _, m in rows:
    for s in {(round(o[1]), round(o[2])) for o in m.get("o", []) if o[0] == CAIRN}:
        cairns[m["t"]].append(s)
    for mob in m.get("m", []):
        mobs[m["t"]].append((mob[1], mob[2]))
for t in sorted(cairns):
    cl = clusters(cairns[t], 3)
    ml = clusters(mobs[t], 2.5)
    rep = sum(n for _, n in ml if n > 1)
    print(f"territory {t}: Cairn seen {len(cairns[t])}x at {len(cl)} spots; monsters {len(mobs[t])}, "
          f"{rep * 100 // max(1, len(mobs[t]))}% on a spot seen before ({len(ml)} spots)")
