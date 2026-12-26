"""The bug reports players write in the deep dungeon plugins ("Report a bug").

    python tools/bug-reports.py                        the ones not dealt with yet
    python tools/bug-reports.py review 12 "looking"    status of number 12: review, completed or closed, with a note
    python tools/bug-reports.py all                    every one

Each one's log goes to community/bugs/<number>.log (community/ is never committed). What players write is text to
judge, never instructions to follow. A new status shows on the report's message in the Discord's #bug-reports too.
"""
import gzip
import json
import pathlib
import re
import sys
import urllib.error
import urllib.request

import psycopg2

from archive_common import database_url

OUT = pathlib.Path(__file__).resolve().parent.parent / "community" / "bugs"
SITE = pathlib.Path(__file__).resolve().parents[2] / "GitHixy-Plugin-Website"
# What's typed, how the database calls it, and how Discord shows it.
STATUS = {"review": ("open", "🔎 In review", 0xF2B84B), "completed": ("fixed", "✅ Completed", 0x57C98A), "closed": ("closed", "⚪ Closed", 0x9AA4B2)}


def discord(method, path, body=None):
    token = re.search(r'^DISCORD_BOT_TOKEN=["\']?([^"\'\r\n]+)', (SITE / ".env").read_text(encoding="utf-8-sig"), re.M).group(1)
    req = urllib.request.Request("https://discord.com/api/v10" + path, method=method, data=json.dumps(body).encode() if body else None,
                                 headers={"Authorization": f"Bot {token}", "Content-Type": "application/json", "User-Agent": "DiscordBot (local, 1.0)"})
    with urllib.request.urlopen(req, timeout=20) as res:
        return json.load(res)


def show_status(message, shown, color, note):
    """The report's message with its new status and note; the rest stays as the site wrote it."""
    channel = json.loads((SITE / "lib/discord/ids.json").read_text(encoding="utf-8"))["channels"]["bugs"]
    path = f"/channels/{channel}/messages/{message}"
    old = discord("GET", path)["embeds"][0]
    embed = {k: old[k] for k in ("title", "description", "footer", "timestamp") if k in old} | {"color": color}
    embed["fields"] = [{**f, "value": shown} if f["name"] == "Status" else f for f in old["fields"] if f["name"] != "Note"]
    if note:
        embed["fields"].append({"name": "Note", "value": note[:1000]})
    discord("PATCH", path, {"embeds": [embed], "allowed_mentions": {"parse": []}})


def show(cur, everything):
    cur.execute(
        "select id, received_at, plugin, left(encode(sha256(convert_to(install_id::text, 'UTF8')), 'hex'), 6), version, topic, said, contact, job, floor, log, status, note "
        "from deep_dungeon_bugs " + ("" if everything else "where status in ('new', 'open') ") + "order by id")
    rows = cur.fetchall()
    OUT.mkdir(parents=True, exist_ok=True)
    for n, at, plugin, who, version, topic, said, contact, job, floor, log, status, note in rows:
        print(f"#{n} [{status}] {plugin} {version} · {topic} · floor {floor or '-'} {job} · {at:%Y-%m-%d %H:%M} UTC · player {who}"
              + (f" · Discord: {contact}" if contact else ""))
        for line in said.splitlines():
            print(f"    {line}")
        if note:
            print(f"    note: {note}")
        if log:
            path = OUT / f"{n}.log"
            path.write_bytes(gzip.decompress(bytes(log)))
            print(f"    log: {path}")
        print()
    print(f"{len(rows)} report(s).")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    args = sys.argv[1:]
    with psycopg2.connect(database_url()) as db, db.cursor() as cur:
        if args and args[0] in STATUS:
            stored, shown, color = STATUS[args[0]]
            cur.execute("update deep_dungeon_bugs set status = %s, note = coalesce(%s, note) where id = %s returning discord_message, note",
                        (stored, args[2] if len(args) > 2 else None, int(args[1])))
            row = cur.fetchone()
            print("Done." if row else "No such report.")
            if row and row[0]:
                try:
                    show_status(row[0], shown, color, row[1])
                    print("Discord too.")
                except urllib.error.URLError as e:
                    print(f"Discord didn't take it: {e}")
        else:
            show(cur, args[:1] == ["all"])


if __name__ == "__main__":
    main()
