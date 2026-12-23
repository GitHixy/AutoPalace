"""Keeps the archive from growing for ever: old replays go, the floors and the fight recordings never do (they're nowhere else).

    python tools/archive-clean.py            delete replays older than 90 days, and the oldest ones past 50 GB
    python tools/archive-clean.py --check    only say which
"""
import os, re, sys, time
from archive_common import REPLAYS, ROOT, log, ready

MAX_DAYS = 90
MAX_BYTES = 50e9
LOG_LINES = 5000
# Only files archive-replays.py put there: anything else in the folder is left alone.
REPLAY = re.compile(r"^(ThePalaceOfTheDead|EurekaOrthos|HeavenOnHigh|PilgrimsTraverse)\w*\.log$")

if not ready():
    sys.exit("The archive's drive isn't there: nothing done")
check = "--check" in sys.argv
files = []
for name in os.listdir(REPLAYS):
    path = os.path.join(REPLAYS, name)
    if REPLAY.match(name) and os.path.isfile(path):
        stat = os.stat(path)
        files.append((stat.st_mtime, stat.st_size, path))
files.sort()
total = sum(size for _, size, _ in files)
gone = freed = 0
for modified, size, path in files:
    if time.time() - modified < MAX_DAYS * 86400 and total - freed <= MAX_BYTES:
        break
    if not check:
        os.remove(path)
    gone += 1
    freed += size
log(f"clean: {len(files)} replays, {total / 1e9:.1f} GB; {'would delete' if check else 'deleted'} {gone} ({freed / 1e9:.1f} GB)")

path = os.path.join(ROOT, "archive.log")
with open(path, encoding="utf-8") as f:
    lines = f.readlines()
if len(lines) > LOG_LINES and not check:
    with open(path, "w", encoding="utf-8") as f:
        f.writelines(lines[-LOG_LINES:])
