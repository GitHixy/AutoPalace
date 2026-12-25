"""What takes our HP, from the fight recordings: each monster's attack, how often it lands, how much it takes, how we died.
Recordings of format 2 also say what each hit was: those make the "damage taken" table.

    python tools/fight_hits.py [autoorthos|autopalace|autoheaven|autopilgrim] [first recording id]
"""
import collections, glob, json, os, re, sys, urllib.request, zipfile
from concurrent.futures import ProcessPoolExecutor
import fight_recording
from archive_common import RECORDINGS, ROOT

BIG = 0.25
NAMES = os.path.join(ROOT, "training", "names.json")
TANKS = {"PLD", "WAR", "DRK", "GNB"}


def one_file(args):
    path, first = args
    casts, big, deaths, hits = [], [], [], []
    with zipfile.ZipFile(path) as z:
        for line in z.read("index.jsonl").splitlines():
            info = json.loads(line)
            if info["id"] < first:
                continue
            _, max_hp, events = fight_recording.read(z.read(f"{info['id']}.ddf"))
            who = {e[2]: e[4] for e in events if e[1] == "actor"}
            hp = [(e[0], e[3]) for e in events if e[1] == "hp" and e[2] == 0]
            drops = [(t, a - b) for (_, a), (t, b) in zip([(0, 1.0)] + hp, hp) if b < a]
            started, ended = {}, []
            for e in events:
                if e[1] == "cast" and e[2]: started[e[2]] = e
                elif e[1] == "cast_end" and e[2] in started:
                    c = started.pop(e[2])
                    if e[0] - c[0] >= c[4] - 0.5: ended.append((e[0], who.get(e[2], 0), c[3]))
            tag = (info["plugin"], info["job"], info["install_id"], info["floor"], info["id"])
            hits += [(*tag, who.get(e[2], 0), e[3], e[4] / max_hp) for e in events if e[1] == "hit"]
            for t, monster, action in ended:
                took = max((d for when, d in drops if t - 0.3 <= when <= t + 1.3), default=0)
                casts.append((*tag, monster, action, took))
            for t, d in drops:
                if d >= BIG:
                    near = [c for c in ended if t - 1.3 <= c[0] <= t + 0.3]
                    big.append((*tag, t, d, near[-1][1:] if near else None))
            if info["died"]:
                last = max((t for t, v in hp if v == 0), default=events[-1][0])
                before = next((v for t, v in reversed(hp) if t < last - 5), 1.0)
                hit = max((d for t, d in drops if last - 0.5 <= t <= last), default=0)
                near = [c for c in ended if last - 1.5 <= c[0] <= last + 0.3]
                on = set()
                for e in events:
                    if e[0] > last - 0.2: break
                    if e[1] == "on_us": (on.add if e[3] else on.discard)(e[2])
                deaths.append((*tag, before, hit, near[-1][1:] if near else None, [who.get(w) for w in on]))
    return casts, big, deaths, hits


def names(sheet, ids):
    """Names from XIVAPI, kept on disk: only the numbers asked for go out."""
    try:
        with open(NAMES, encoding="utf-8") as f: known = json.load(f)
    except FileNotFoundError:
        known = {}
    field = "Singular" if sheet == "BNpcName" else "Name"
    missing = [i for i in ids if i and f"{sheet}/{i}" not in known]
    for k in range(0, len(missing), 100):
        url = f"https://v2.xivapi.com/api/sheet/{sheet}?rows={','.join(map(str, missing[k:k + 100]))}&fields={field}&language=en"
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=20) as r:
            for row in json.load(r)["rows"]: known[f"{sheet}/{row['row_id']}"] = row["fields"][field]
    with open(NAMES, "w", encoding="utf-8") as f: json.dump(known, f)
    return lambda i: known.get(f"{sheet}/{i}") or f"#{i}"


def damage_taken(hits, action, monster):
    """Which attacks took the most, tanks and the others apart."""
    for tank in (True, False):
        mine = [h for h in hits if (h[1] in TANKS) == tank]
        if not mine: continue
        total, floors, by = sum(h[7] for h in mine), len({h[4] for h in mine}), collections.defaultdict(list)
        for h in mine: by[(h[5], h[6])].append(h[7])
        print(f"\n-- damage taken, {'tanks' if tank else 'other jobs'}: {floors} floors, {total / floors:.1f} times our max HP a floor")
        for (m, a), took in sorted(by.items(), key=lambda kv: -sum(kv[1]))[:15]:
            print(f"{action(a) + ' - ' + monster(m):62}{sum(took) / total:5.0%} of it, {len(took):5} hits, {sum(took) / len(took):4.0%} each, worst {max(took):.0%}")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    plugin = next((a for a in sys.argv[1:] if not a.isdigit()), "*")
    first = int(next((a for a in sys.argv[1:] if a.isdigit()), 0))
    with ProcessPoolExecutor(4) as pool:
        parts = list(pool.map(one_file, [(f, first) for f in glob.glob(os.path.join(RECORDINGS, plugin, "*.zip"))]))
    casts, big, deaths, hits = (sum((p[i] for p in parts), []) for i in range(4))
    action = names("Action", {c[6] for c in casts + hits})
    monster = names("BNpcName", {c[5] for c in casts + hits} | {m for d in deaths for m in d[8]})
    for p in sorted({c[0] for c in casts}):
        mine = [c for c in casts if c[0] == p]
        by = collections.defaultdict(list)
        for c in mine: by[(c[5], c[6])].append(c)
        b = [x for x in big if x[0] == p]
        print(f"\n== {p}: {len(mine)} casts finished near us; {len(b)} hits of {BIG:.0%} or more, {sum(x[7] is None for x in b)} of them with no cast")
        print(f"{'attack':62}{'casts':>6}{'big':>5}{'lands':>7}{'avg big':>8}{'worst':>7}{'players':>8}  tank / other lands")
        def lands(cs): return f"{sum(c[7] >= BIG for c in cs) / len(cs):.0%} of {len(cs)}" if cs else "-"
        for (m, a), cs in sorted(by.items(), key=lambda kv: -sum(c[7] for c in kv[1] if c[7] >= BIG))[:22]:
            hard = [c[7] for c in cs if c[7] >= BIG]
            if not hard: break
            print(f"{action(a) + ' - ' + monster(m):62}{len(cs):6}{len(hard):5}{len(hard) / len(cs):7.0%}{sum(hard) / len(hard):8.0%}{max(hard):7.0%}{len({c[2] for c in cs}):8}  "
                  f"{lands([c for c in cs if c[1] in TANKS])} / {lands([c for c in cs if c[1] not in TANKS])}")
        damage_taken([h for h in hits if h[0] == p], action, monster)
    print("\n== deaths: job, floor, HP 5 s before, last hit, from, how many on us")
    for d in sorted(deaths, key=lambda d: (d[0], d[3])):
        print(f"{d[0][4:]:7}{d[1]} {d[3]:4}  {d[5]:4.0%} -> hit {d[6]:4.0%}  {action(d[7][1]) + ' - ' + monster(d[7][0]) if d[7] else 'no cast':50} {len(d[8])}: {', '.join(monster(m) for m in d[8][:4])}  #{d[4]}")


if __name__ == "__main__":
    main()
