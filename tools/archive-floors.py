"""Saves the floors on the site's database to disk and frees the space their heavy columns take there.

    python tools/archive-floors.py            archive the floors older than 3 days
    python tools/archive-floors.py --check    say what it would do, change nothing
    python tools/archive-floors.py --shrink   also give the freed space back to the database (locks a table for seconds)

Each run writes floors/<plugin>/<first id>-<last id>.jsonl.gz, one floor per line with every column. The file is read back
and counted against the database before deep_dungeon_roll (GitHixy-Plugin-Website/supabase/deep_dungeon_archive.sql) adds the
map, hits and engaged columns up into small totals and empties them. The statistics on the site stay the same.
"""
import glob, gzip, json, os, subprocess, sys
import psycopg2
from archive_common import FLOORS, database_url, log, ready

# Plugin on the site -> its way out, as deep_dungeon_roll wants it. A new deep dungeon plugin goes here.
PLUGINS = {"autopalace": 2007188, "autoorthos": 2013287, "autoheaven": 2009507, "autopilgrim": 2014756}
KEEP_DAYS = 3


class Pipe:
    """COPY's output, a floor per line, into a gzip file."""

    def __init__(self, path):
        self.file = gzip.open(path, "wb", compresslevel=6)

    def write(self, data):
        self.file.write(data if isinstance(data, bytes) else data.encode())
        return len(data)


def finish_old_parts(folder, last_id):
    """A run cut short: its file is good if the database had already let go of the floors, else they're still there."""
    for part in glob.glob(os.path.join(folder, "*.part")):
        to = int(os.path.basename(part).split(".")[0].split("-")[1])
        if to <= last_id:
            os.replace(part, part[: -len(".part")])
            log(f"kept {os.path.basename(part)} from a run cut short")
        else:
            os.remove(part)


def read_back(path):
    """How many floors the file holds, and the sum of their ids. Every line has to parse."""
    count = total = 0
    with gzip.open(path, "rt", encoding="utf-8") as f:
        for line in f:
            count += 1
            total += json.loads(line)["id"]
    return count, total


def archive(db, plugin, exit_id, check):
    table = f"{plugin}_floors"  # from PLUGINS, never from outside
    folder = os.path.join(FLOORS, plugin)
    os.makedirs(folder, exist_ok=True)
    cur = db.cursor()
    cur.execute("select coalesce((select last_id from deep_dungeon_archive where plugin = %s), 0)", (plugin,))
    last_id = cur.fetchone()[0]
    if not check:
        finish_old_parts(folder, last_id)
    cur.execute(f"select max(id) from {table} where received_at < now() - make_interval(days => %s)", (KEEP_DAYS,))
    to = cur.fetchone()[0]
    if to is None or to <= last_id:
        log(f"{plugin}: nothing older than {KEEP_DAYS} days to archive")
        db.rollback()
        return False
    cur.execute(f"select count(*), sum(id) from {table} where id > %s and id <= %s", (last_id, to))
    expected = tuple(int(v) for v in cur.fetchone())
    if check:
        log(f"{plugin}: would archive {expected[0]} floors (ids {last_id + 1}-{to})")
        db.rollback()
        return False

    path = os.path.join(folder, f"{last_id + 1}-{to}.jsonl.gz")
    part = path + ".part"
    out = Pipe(part)
    # Control characters as separators, so that COPY's csv form leaves the JSON as it is.
    cur.copy_expert(
        f"copy (select row_to_json(f)::text from {table} f where id > {int(last_id)} and id <= {int(to)} order by id) "
        "to stdout with (format csv, delimiter e'\\x01', quote e'\\x02')", out)
    out.file.close()
    found = read_back(part)
    if found != expected:
        raise RuntimeError(f"{plugin}: the file holds {found}, the database {expected}. Nothing was removed")

    cur.execute("select deep_dungeon_roll(%s, %s, %s)", (plugin, exit_id, to))
    rolled = cur.fetchone()[0]
    if rolled != expected[0]:
        raise RuntimeError(f"{plugin}: {rolled} floors added up, {expected[0]} saved. Undone")
    db.commit()
    os.replace(part, path)
    log(f"{plugin}: {rolled} floors saved to {path} ({os.path.getsize(path) / 1e6:.1f} MB) and slimmed down on the database")
    return True


def main():
    if not ready():
        sys.exit("The archive's drive isn't there: nothing done")
    check = "--check" in sys.argv
    # One view of the data from the count to the end: floors that arrive meanwhile wait for the next run.
    db = psycopg2.connect(database_url(), connect_timeout=20)
    db.set_session(isolation_level="REPEATABLE READ")
    failed = False
    done = []
    for plugin, exit_id in PLUGINS.items():
        try:
            if archive(db, plugin, exit_id, check):
                done.append(plugin)
        except Exception as e:
            db.rollback()
            failed = True
            log(f"FAILED {plugin}: {e}")
    db.close()
    if not check:
        db = psycopg2.connect(database_url(), connect_timeout=20)
        db.autocommit = True
        cur = db.cursor()
        for plugin in done:
            cur.execute(f"vacuum {'(full, analyze)' if '--shrink' in sys.argv else '(analyze)'} {plugin}_floors")
        cur.execute("select pg_size_pretty(pg_database_size(current_database()))")
        log(f"database: {cur.fetchone()[0]}")
        db.close()
        if done:
            # The traps those floors showed live on in the built map.
            made = subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "trap-map.py"), "--site"],
                                  capture_output=True, text=True)
            log("trap map: " + (made.stdout.strip() or made.stderr.strip()[-300:]))
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
