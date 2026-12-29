"""How hard each monster hits, from the players' fight recordings: the share of our max HP it takes in 10 seconds on us.

    python tools/monster-threat.py    writes ../DeepDungeonCore/data/monster-threat.json (in thousandths, by dungeon and name id)

The core kills first the one that takes the most for the HP it has left (ThreatRule). A monster seen for little time is
pulled toward its dungeon's average.
"""
import collections, glob, json, multiprocessing, os, sys, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
RECORDINGS = "E:/Deep Dungeon Data/recordings"
OUT = os.path.join(HERE, "..", "..", "DeepDungeonCore", "data", "monster-threat.json")
PLUGINS = {"autopalace": "AutoPalace", "autoheaven": "AutoHeaven", "autoorthos": "AutoOrthos", "autopilgrim": "AutoPilgrim"}
PRIOR = 60    # seconds of the average added to each
ENOUGH = 40   # seconds on us, or it's left out


def one(path):
    import fight_recording
    taken, seconds = collections.Counter(), collections.Counter()
    plugin = os.path.basename(os.path.dirname(path))
    with zipfile.ZipFile(path) as z:
        for line in z.read("index.jsonl").splitlines():
            about = json.loads(line)
            if about["floor"] % 10 == 0: continue
            try: _, most, events = fight_recording.read(z.read(f"{about['id']}.ddf"))
            except Exception: continue
            # The first recordings had no hits in them.
            if not most or not any(e[1] == "hit" for e in events): continue
            names, since = {}, {}
            for at, kind, who, *rest in events:
                if kind == "actor": names[who] = rest[1]
                elif kind == "hit" and who: taken[names.get(who)] += rest[1] / most
                elif kind == "on_us" and rest[0]: since.setdefault(who, at)
                elif kind in ("on_us", "dead") and who in since: seconds[names.get(who)] += at - since.pop(who)
            for who, at in since.items(): seconds[names.get(who)] += events[-1][0] - at
    return plugin, taken, seconds


if __name__ == "__main__":
    sums = {p: (collections.Counter(), collections.Counter()) for p in PLUGINS}
    with multiprocessing.Pool(6) as pool:
        for plugin, taken, seconds in pool.imap_unordered(one, glob.glob(f"{RECORDINGS}/*/*.zip")):
            if plugin in sums: sums[plugin][0].update(taken); sums[plugin][1].update(seconds)
    out = {}
    for plugin, (taken, seconds) in sums.items():
        average = sum(taken.values()) / max(1, sum(seconds.values()))
        out[PLUGINS[plugin]] = {"0": round(10000 * average)} | {
            str(m): round(10000 * (taken[m] + PRIOR * average) / (s + PRIOR)) for m, s in sorted(seconds.items(), key=lambda x: x[0] or 0) if m and s >= ENOUGH}
        print(PLUGINS[plugin], len(out[PLUGINS[plugin]]) - 1, "monsters, average", out[PLUGINS[plugin]]["0"])
    with open(OUT, "w", encoding="utf-8", newline="\n") as f: json.dump(out, f, separators=(",", ":")); f.write("\n")
