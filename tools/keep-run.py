"""Copies one player's run to the archive's kept-runs folder: every floor whole, and its fight recordings.

    python tools/keep-run.py autopalace MCH 170      the newest MCH run that got to floor 170

Run again as the run goes on: the copy is brought up to date. Nothing is removed from the database or the archive.
"""
import glob, hashlib, json, os, sys, zipfile
import psycopg2
from archive_common import RECORDINGS, ROOT, database_url, log, ready

plugin, job, reached = sys.argv[1], sys.argv[2], int(sys.argv[3])
if plugin not in ("autopalace", "autoorthos", "autoheaven", "autopilgrim"):
    sys.exit("autopalace, autoorthos, autoheaven or autopilgrim")
if not ready():
    sys.exit("the archive's drive isn't there")

cur = psycopg2.connect(database_url()).cursor()
cur.execute(f"select install_id::text, played_at from {plugin}_floors where job = %s and kind = 'title' and floor = %s "
            "order by played_at desc limit 1", (job, reached))
found = cur.fetchone()
if not found:
    sys.exit(f"no {job} title run got to floor {reached}")
player, at = found

cur.execute(f"select to_jsonb(f) from {plugin}_floors f where install_id = %s and job = %s and kind = 'title' order by played_at",
            (player, job))
runs = [[]]
for (row,) in cur:
    last = runs[-1][-1] if runs[-1] else None
    # A floor split by a plugin update has two rows; a lower one, or one after a KO, is a new run.
    if last and (row["floor"] < last["floor"] or last["died"] or last["timed_out"]):
        runs.append([])
    runs[-1].append(row)
run = next(r for r in reversed(runs) if any(f["floor"] == reached for f in r))
start, end = run[0]["played_at"], run[-1]["played_at"]

# Recordings carry the same played_at as their floor; compared to the second, since the two are written differently.
second = lambda t: str(t).replace(" ", "T")[:19]
wanted = {second(f["played_at"]) for f in run}
recordings = {}
for path in glob.glob(os.path.join(RECORDINGS, plugin, "*.zip")):
    with zipfile.ZipFile(path) as z:
        for line in z.read("index.jsonl").splitlines():
            info = json.loads(line)
            if info["install_id"] == player and info["job"] == job and second(info["played_at"]) in wanted:
                recordings[info["id"]] = (info, z.read(f"{info['id']}.ddf"))
cur.execute("select to_jsonb(r) - 'data', data from deep_dungeon_recordings r where plugin = %s and install_id = %s and job = %s",
            (plugin, player, job))
for info, data in cur:
    if second(info["played_at"]) in wanted:
        recordings[info["id"]] = (info, bytes(data))

folder = os.path.join(ROOT, "kept-runs", plugin)
os.makedirs(folder, exist_ok=True)
name = f"{job}-{second(start)[:10]}-{hashlib.md5(player.encode()).hexdigest()[:5]}.zip"
path = os.path.join(folder, name)
with zipfile.ZipFile(path + ".part", "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("floors.jsonl", "\n".join(json.dumps(f) for f in run))
    z.writestr("index.jsonl", "\n".join(json.dumps(recordings[i][0]) for i in sorted(recordings)))
    for i in sorted(recordings):
        z.writestr(f"{i}.ddf", recordings[i][1])
os.replace(path + ".part", path)

floors = {f["floor"] for f in run}
recorded = sorted({info["floor"] for info, _ in recordings.values()})
log(f"kept run: {plugin} {name}, floors {min(floors)}-{max(floors)} ({len(floors)} of {max(floors) - min(floors) + 1}), "
    f"{len(recordings)} recordings (floors {recorded[0]}-{recorded[-1]}), {os.path.getsize(path) / 1e6:.1f} MB"
    if recorded else f"kept run: {plugin} {name}, {len(floors)} floors, no recordings")
