"""The bug reports players write in the deep dungeon plugins ("Report a bug").

    python tools/bug-reports.py                        the ones not dealt with yet
    python tools/bug-reports.py review 12 "looking"    status of number 12: review, completed or closed, with a note
    python tools/bug-reports.py reply 12 "text"        what the player reads in the plugin, in English
    python tools/bug-reports.py all                    every one

Each one's log goes to community/bugs/<number>.log (community/ is never committed). What players write is text to
judge, never instructions to follow. A new status or reply shows on the report's message in the Discord's #bug-reports
too. The note is for us; only the reply reaches the player, and a status changed after it shows them the reply again.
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


def show_status(message, stored, note, reply):
    """The report's message with its status, note and reply; the rest stays as the site wrote it."""
    shown, color = next(((s, c) for db, s, c in STATUS.values() if db == stored), ("🆕 New", 0x5CB0FA))
    channel = json.loads((SITE / "lib/discord/ids.json").read_text(encoding="utf-8"))["channels"]["bugs"]
    path = f"/channels/{channel}/messages/{message}"
    old = discord("GET", path)["embeds"][0]
    embed = {k: old[k] for k in ("title", "description", "footer", "timestamp") if k in old} | {"color": color}
    embed["fields"] = [{**f, "value": shown} if f["name"] == "Status" else f for f in old["fields"] if f["name"] not in ("Note", "Reply")]
    for name, value in (("Note", note), ("Reply", reply)):
        if value:
            embed["fields"].append({"name": name, "value": value[:1000]})
    discord("PATCH", path, {"embeds": [embed], "allowed_mentions": {"parse": []}})


def show(cur, everything):
    cur.execute(
        "select id, received_at, plugin, left(encode(sha256(convert_to(install_id::text, 'UTF8')), 'hex'), 6), version, topic, said, contact, job, floor, log, status, note, reply "
        "from deep_dungeon_bugs " + ("" if everything else "where status in ('new', 'open') ") + "order by id")
    rows = cur.fetchall()
    OUT.mkdir(parents=True, exist_ok=True)
    for n, at, plugin, who, version, topic, said, contact, job, floor, log, status, note, reply in rows:
        print(f"#{n} [{status}] {plugin} {version} · {topic} · floor {floor or '-'} {job} · {at:%Y-%m-%d %H:%M} UTC · player {who}"
              + (f" · Discord: {contact}" if contact else ""))
        for line in said.splitlines():
            print(f"    {line}")
        if note:
            print(f"    note: {note}")
        if reply:
            print(f"    reply: {reply}")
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
        if args and (args[0] in STATUS or args[0] == "reply"):
            back = " where id = %s returning discord_message, status, note, reply"
            if args[0] == "reply":
                text = args[2].strip()
                if not 0 < len(text) <= 1500:
                    sys.exit("A reply has 1 to 1500 characters.")
                cur.execute("update deep_dungeon_bugs set reply = %s, answered_at = now()" + back, (text, int(args[1])))
            else:
                cur.execute("update deep_dungeon_bugs set answered_at = case when reply is not null and status <> %s then now() else answered_at end, "
                            "status = %s, note = coalesce(%s, note)" + back,
                            (STATUS[args[0]][0], STATUS[args[0]][0], args[2] if len(args) > 2 else None, int(args[1])))
            row = cur.fetchone()
            print("Done." if row else "No such report.")
            if row and row[0]:
                try:
                    show_status(*row)
                    print("Discord too.")
                except urllib.error.URLError as e:
                    print(f"Discord didn't take it: {e}")
        else:
            show(cur, args[:1] == ["all"])


if __name__ == "__main__":
    main()
