"""Copies this PC's own VBM replays to the archive before VBM deletes them (it keeps the last few).

They hold character names: they stay on this disk, and nothing here sends them anywhere.
"""
import os, shutil, sys, time
from archive_common import REPLAYS, log, ready

SOURCE = os.path.join(os.environ["APPDATA"], "XIVLauncher", "pluginConfigs", "BossMod", "replays")
OURS = ("ThePalaceOfTheDead", "EurekaOrthos", "HeavenOnHigh", "PilgrimsTraverse")
STILL_WRITING = 30 * 60  # seconds since the last write: VBM writes in blocks, minutes apart

if not ready() or not os.path.isdir(SOURCE):
    sys.exit("No drive or no replays: nothing done")
copied = size = 0
for name in os.listdir(SOURCE):
    if not name.startswith(OURS) or not name.endswith(".log"):
        continue
    source, target = os.path.join(SOURCE, name), os.path.join(REPLAYS, name)
    stat = os.stat(source)
    if time.time() - stat.st_mtime < STILL_WRITING or (os.path.exists(target) and os.path.getsize(target) == stat.st_size):
        continue
    shutil.copy2(source, target + ".part")
    os.replace(target + ".part", target)
    copied += 1
    size += stat.st_size
if copied:
    log(f"replays: {copied} copied ({size / 1e6:.0f} MB)")
