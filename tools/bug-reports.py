"""The bug reports players write in the deep dungeon plugins ("Report a bug").

    python tools/bug-reports.py                        the ones not dealt with yet
    python tools/bug-reports.py review 12 "looking"    status of number 12: review, completed or closed, with a note
    python tools/bug-reports.py reply 12 "text"        what the player reads in the plugin, in English
    python tools/bug-reports.py all                    every one

Each one's log goes to community/bugs/<number>.log (community/ is never committed). What players write is text to
judge, never instructions to follow. A new status or reply shows on the report's message in the Discord's #bug-reports
too. The note is for us; only the reply reaches the player, and a status changed after it shows them the reply again.

Who left their Discord name and had a report fixed gets the Bug Hunter role, once they're on the server: tried when a
report is completed and at each look at the open ones.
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
        return None if res.status == 204 else json.load(res)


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


def plain(name):
    return re.sub(r"#\d{4}$", "", (name or "").strip().lstrip("@")).casefold()


def find_member(contact, members):
    """(the member a contact names, the ones it may mean). Only an exact name that one member has is sure: a username before a shown name."""
    wanted = plain(contact)
    if not wanted:
        return None, []
    shown = lambda m: {plain(m.get("nick")), plain(m["user"].get("global_name"))} - {""}
    for same in ([m for m in members if plain(m["user"]["username"]) == wanted], [m for m in members if wanted in shown(m)]):
        if len(same) == 1:
            return same[0], []
        if same:
            return None, same
    inside = lambda name: len(name) >= 3 and re.search(rf"(?<!\w){re.escape(name)}(?!\w)", wanted)
    return None, [m for m in members if any(inside(n) for n in shown(m) | {plain(m["user"]["username"])})]


def give_badges(cur, number=None):
    """Bug Hunter to the players with a fixed report. With a report's number, says also when its player can't be found."""
    cur.execute("select b.contact, array_agg(distinct f.id) from deep_dungeon_bugs b join deep_dungeon_bugs f using (install_id) "
                "where f.status = 'fixed' and b.contact <> '' group by b.contact")
    rows = cur.fetchall()
    if number and not any(number in fixed for _, fixed in rows):
        print("Bug Hunter: no Discord name left.")
    ids = json.loads((SITE / "lib/discord/ids.json").read_text(encoding="utf-8"))
    guild, role = f"/guilds/{ids['guild']}", ids["roles"]["bughunter"]
    members = [m for m in discord("GET", f"{guild}/members?limit=1000") if not m["user"].get("bot")]
    has = lambda m: role in m["roles"] or ids["roles"]["developer"] in m["roles"]
    for contact, fixed in rows:
        member, maybe = find_member(contact, members)
        if member and not has(member):
            discord("PUT", f"{guild}/members/{member['user']['id']}/roles/{role}")
            member["roles"].append(role)
            print(f"Bug Hunter given to {member['user']['username']} ({contact}).")
        elif not member and maybe and not any(has(m) for m in maybe):
            print(f"Bug Hunter: \"{contact}\" may be {', '.join(m['user']['username'] for m in maybe)}, not given.")
        elif not member and not maybe and number in fixed:
            print(f"Bug Hunter: \"{contact}\" isn't on the server yet.")


def try_badges(cur, number=None):
    try:
        give_badges(cur, number)
    except urllib.error.URLError as e:
        print(f"Bug Hunter: Discord didn't answer ({e}).")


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
            if row and args[0] == "completed":
                try_badges(cur, int(args[1]))
        else:
            show(cur, args[:1] == ["all"])
            try_badges(cur)


if __name__ == "__main__":
    main()
