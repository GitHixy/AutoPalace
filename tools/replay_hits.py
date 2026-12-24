"""What lands on us and how we were moving, from the VBM replays in the archive (exact damage, positions and cast areas).

    python tools/replay_hits.py [part of the file name] [--each NAME]    --each lists every cast of that attack
"""
import bisect, collections, glob, json, math, os, re, statistics, struct, sys, urllib.request
from concurrent.futures import ProcessPoolExecutor
import brotli
from archive_common import REPLAYS, ROOT

SHEET = os.path.join(ROOT, "training", "actions.json")
SHAPES = {1: "target", 2: "circle", 3: "cone", 4: "line", 5: "circle", 6: "circle", 7: "ground", 8: "charge", 10: "donut", 12: "line", 13: "cone"}
DAMAGE = (3, 5, 6)


def unpack(path):
    raw, d, out = open(path, "rb").read(), brotli.Decompressor(), []
    for i in range(4, len(raw), 65536):
        try: out.append(d.process(raw[i:i + 65536]))
        except brotli.error: break
    return b"".join(out)


def one_file(path):
    """Every enemy cast that finished within 60 y: (file, floor, second, action, cast time, monster, start gap, end gap, walked, first step, share of HP, dead)."""
    o, rows = unpack(path), []
    # Others can stand at the entrance: we are the player who acts the most.
    acts = collections.Counter(w for w in (struct.unpack_from("<Q", o, m.start() + 4)[0] for m in re.finditer(b"CST!", o) if m.start() + 12 < len(o)) if w >> 28 == 1)
    if not acts: return rows
    me, trail, times = acts.most_common(1)[0][0], [], []
    pos, casts, clock, first, floor = {}, {}, 0.0, None, 0
    hp = next(struct.unpack_from("<II", o, m.start() + 12) for m in re.finditer(b"HP  " + re.escape(struct.pack("<Q", me)), o))
    name = os.path.basename(path)[:-4]
    for m in re.finditer(b"FRAM|CST[!+]|MOVE|HP  |DDPG", o):
        s, tag = m.start(), m.group()
        if s + 700 > len(o): break
        if tag == b"FRAM":
            v = struct.unpack_from("<Q", o, s + 28)[0] / 1e7
            first = first or v
            if 0 <= v - first < 9000: clock = v - first
            continue
        if tag == b"DDPG":
            floor = o[s + 5]
            continue
        who = struct.unpack_from("<Q", o, s + 4)[0]
        if tag == b"MOVE":
            p = struct.unpack_from("<fff", o, s + 12)
            if not all(abs(c) < 5000 for c in p): continue
            pos[who] = p
            if who == me: trail.append(p); times.append(clock)
            continue
        if tag == b"HP  ":
            if who == me: hp = struct.unpack_from("<II", o, s + 12)
            continue
        if who >> 28 != 4 or who not in pos or me not in pos: continue
        action = struct.unpack_from("<I", o, s + 12)[0]
        if action >> 24 != 1: continue
        action &= 0xffffff
        if tag == b"CST+":
            casts[who] = (action, clock, struct.unpack_from("<f", o, s + 40)[0], math.dist(pos[who][::2], pos[me][::2]), pos[me], struct.unpack_from("<Q", o, s + 16)[0])
            continue
        if who not in casts or casts[who][0] != action: continue
        _, began, length, gap, stood, target = casts.pop(who)
        end = math.dist(pos[who][::2], pos[me][::2])
        if gap > 60: continue
        took = 0
        for j in range(min(struct.unpack_from("<I", o, s + 56)[0], 8)):
            q = s + 60 + j * 72
            if struct.unpack_from("<Q", o, q)[0] != me: continue
            for z in range(8):
                e = q + 8 + z * 8
                if o[e] in DAMAGE: took += struct.unpack_from("<H", o, e + 6)[0] + (o[e + 4] << 16 if o[e + 5] & 0x40 else 0)
        a, b = bisect.bisect_left(times, began), len(times)
        moved = next((times[i] - began for i in range(a, b) if math.dist(trail[i][::2], stood[::2]) > 1), None)
        rows.append((name, floor, clock, action, length, who, gap, end, math.dist(stood[::2], pos[me][::2]), moved, took / max(1, hp[1]), hp[0] <= took, target == me))
    return rows


def sheet(ids):
    try:
        with open(SHEET, encoding="utf-8") as f: known = json.load(f)
    except FileNotFoundError: known = {}
    missing = sorted(i for i in ids if str(i) not in known)
    for k in range(0, len(missing), 100):
        url = f"https://v2.xivapi.com/api/sheet/Action?rows={','.join(map(str, missing[k:k + 100]))}&fields=Name,CastType,EffectRange,XAxisModifier&language=en"
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=20) as r:
            for row in json.load(r)["rows"]:
                f = row["fields"]
                known[str(row["row_id"])] = [f["Name"], f["CastType"], f["EffectRange"], f["XAxisModifier"]]
    with open(SHEET, "w", encoding="utf-8") as f: json.dump(known, f)
    return lambda i: known.get(str(i), [f"#{i}", 0, 0, 0])


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    args = sys.argv[1:]
    each = args[args.index("--each") + 1] if "--each" in args else None
    part = next((a for a in args if not a.startswith("--") and a != each), "")
    files = [f for f in glob.glob(os.path.join(REPLAYS, "*.log")) if part in os.path.basename(f)]
    with ProcessPoolExecutor(6) as pool: rows = [r for x in pool.map(one_file, files) for r in x]
    info = sheet({r[3] for r in rows})
    if each:
        for r in rows:
            if info(r[3])[0] != each: continue
            print(f"{r[0][-32:]} floor {r[1]:3} at {r[2]:6.0f}s cast {r[4]:.1f}s: {r[6]:4.1f} -> {r[7]:4.1f} y off, walked {r[8]:4.1f}, first step {'never' if r[9] is None else f'{r[9]:.1f}s'}  {f'HIT {r[10]:.0%}' if r[10] else 'clear'}")
        return
    print(f"{len(files)} replays, {len(rows)} casts")
    by = collections.defaultdict(list)
    for r in rows: by[r[3]].append(r)
    for title, single in (("areas (avoidable)", False), ("aimed at one target", True)):
        print(f"\n== {title}\n{'attack':34}{'shape':>14}{'cast':>6}{'casts':>7}{'hit':>5}{'avg':>6}{'max':>6} | hits: never moved, first step, walked, still {'':3}floors")
        table = []
        for a, rs in by.items():
            n, kind, reach, width = info(a)
            if (kind == 1) != single: continue
            hits = [r for r in rs if r[10] >= 0.05]
            if hits: table.append((sum(r[10] for r in hits), n, kind, reach, width, rs, hits))
        for _, n, kind, reach, width, rs, hits in sorted(table, key=lambda x: -x[0])[:32 if not single else 14]:
            steps = [r[9] for r in hits if r[9] is not None]
            shape = f"{SHAPES.get(kind, kind)} {reach}" + (f"x{width}" if kind in (4, 12) else "")
            print(f"{n[:33]:34}{shape:>14}{rs[0][4]:6.1f}{len(rs):7}{len(hits):5}{statistics.mean(r[10] for r in hits):6.0%}{max(r[10] for r in hits):6.0%} | "
                  f"{sum(r[9] is None for r in hits):4}{statistics.median(steps) if steps else 0:10.1f}s{statistics.median(r[8] for r in hits):7.1f}y  {statistics.median(r[7] for r in hits):5.1f}y off   {min(r[1] for r in hits)}-{max(r[1] for r in hits)}")


if __name__ == "__main__":
    main()
