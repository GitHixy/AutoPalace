"""Moves the fight recordings from the site's database to disk: recordings/<plugin>/<first id>-<last id>.zip.

    python tools/archive-recordings.py            save them and delete them from the database
    python tools/archive-recordings.py --check    only say how many there are

Each zip has one <id>.ddf per floor (fight_recording.py reads them) and index.jsonl, a line per floor with its install id
and time, which are those of the floor's report. It's read back in full before the database lets go of them.
"""
import json, os, sys, zipfile
import psycopg2
from archive_common import RECORDINGS, database_url, log, ready

PER_FILE = 2000  # about 12 MB
FIELDS = ("id", "plugin", "install_id", "played_at", "version", "job", "kind", "floor", "died", "bytes")


def save(cur, plugin):
    """One file's worth. How many were saved: 0 when there are none left."""
    cur.execute(f"select {', '.join(FIELDS)}, data from deep_dungeon_recordings where plugin = %s order by id limit %s", (plugin, PER_FILE))
    rows = [(dict(zip(FIELDS, row)), bytes(row[-1])) for row in cur.fetchall()]
    if not rows:
        return 0
    folder = os.path.join(RECORDINGS, plugin)
    os.makedirs(folder, exist_ok=True)
    ids = [info["id"] for info, _ in rows]
    path = os.path.join(folder, f"{ids[0]}-{ids[-1]}.zip")
    with zipfile.ZipFile(path + ".part", "w") as z:
        for info, data in rows:
            z.writestr(f"{info['id']}.ddf", data)
        z.writestr("index.jsonl", "".join(json.dumps(info, default=str) + "\n" for info, _ in rows), zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(path + ".part") as z:
        if any(z.read(f"{info['id']}.ddf") != data for info, data in rows) or len(z.read("index.jsonl").splitlines()) != len(rows):
            raise RuntimeError(f"{path}: not what the database holds. Nothing was removed")
    os.replace(path + ".part", path)
    cur.execute("delete from deep_dungeon_recordings where id = any(%s)", (ids,))
    if cur.rowcount != len(ids):
        raise RuntimeError(f"{plugin}: {cur.rowcount} deleted, {len(ids)} saved. Undone")
    log(f"{plugin}: {len(ids)} fight recordings saved to {path} ({os.path.getsize(path) / 1e6:.1f} MB)")
    return len(ids)


def main():
    if not ready():
        sys.exit("The archive's drive isn't there: nothing done")
    db = psycopg2.connect(database_url(), connect_timeout=20)
    cur = db.cursor()
    cur.execute("select plugin, count(*), sum(bytes) from deep_dungeon_recordings group by plugin")
    waiting = cur.fetchall()
    if "--check" in sys.argv:
        for plugin, count, size in waiting:
            print(f"{plugin}: {count} recordings waiting ({size / 1e6:.1f} MB)")
        return
    for plugin, _, _ in waiting:
        try:
            while save(cur, plugin):
                db.commit()
        except Exception as e:
            db.rollback()
            log(f"FAILED {plugin} recordings: {e}")
            sys.exit(1)


if __name__ == "__main__":
    main()
