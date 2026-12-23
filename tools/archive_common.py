"""Where the archive of the deep dungeon data is, and its log. Used by the archive-*.py scripts."""
import datetime, os, re, sys

ROOT = os.environ.get("DEEP_DUNGEON_ARCHIVE", r"E:\Deep Dungeon Data")
FLOORS = os.path.join(ROOT, "floors")
REPLAYS = os.path.join(ROOT, "replays")
RECORDINGS = os.path.join(ROOT, "recordings")


def ready():
    """The drive is there; the folders too, made the first time."""
    if not os.path.isdir(os.path.splitdrive(ROOT)[0] + os.sep):
        return False
    os.makedirs(FLOORS, exist_ok=True)
    os.makedirs(REPLAYS, exist_ok=True)
    os.makedirs(RECORDINGS, exist_ok=True)
    return True


def log(text):
    """To the archive's log, and to the screen when there is one (the scheduled tasks have none)."""
    with open(os.path.join(ROOT, "archive.log"), "a", encoding="utf-8") as f:
        f.write(f"{datetime.datetime.now():%Y-%m-%d %H:%M:%S} {text}\n")
    if sys.stdout:
        print(text)


def database_url():
    """DATABASE_URL from GitHixy-Plugin-Website/.env. Never print it."""
    env = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "GitHixy-Plugin-Website", ".env")
    with open(env, encoding="utf-8") as f:
        return re.search(r"^DATABASE_URL=(.*)$", f.read(), re.M).group(1).strip().strip("\"'")
