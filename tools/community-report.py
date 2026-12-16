"""What every AutoPalace installation is telling us, as a report to read before working on the plugin.

    python tools/community-report.py

Downloads the site's development report (api/autopalace/knowledge?dev=1: anonymous figures summed up in the
database) and writes community/REPORT.md, also printed. The first thing to read at the start of a session.
"""
import json
import pathlib
import sys
import urllib.request

URL = "https://githixypluginffxiv.vercel.app/api/autopalace/knowledge?dev=1"
OUT = pathlib.Path(__file__).resolve().parent.parent / "community" / "REPORT.md"


def pct(v):
    return f"{float(v) * 100:.0f}%"


def main():
    req = urllib.request.Request(URL, headers={"User-Agent": "AutoPalace-dev-report"})
    with urllib.request.urlopen(req, timeout=60) as r:
        d = json.load(r)
    k = d.get("knowledge") or {}
    out = []
    w = out.append
    w(f"# AutoPalace community report ({d['updated'][:16].replace('T', ' ')} UTC)")
    w("")
    w(f"Installations: {d['installs']} in total, {d['activeDay']} active in the last 24 hours.")
    w("")

    w("## Versions (newest first)")
    w("| version | installs | floors | title deaths | timeouts | deaths/100 floors | deepest | last seen |")
    w("|---|---|---|---|---|---|---|---|")
    for v in d.get("versions", [])[:15]:
        w(f"| {v['version']} | {v['installs']} | {v['floors']} | {v['title_deaths']} | {v['timeouts']} | {v['deaths_per_100']} | {v['deepest']} | {str(v['last_seen'])[:16]} |")
    w("")

    w("## Killers of the last 7 days")
    w("| monster | deaths | installs | floors | roles |")
    w("|---|---|---|---|---|")
    for x in d.get("killersWeek", []):
        w(f"| {x['name']} | {x['deaths']} | {x['installs']} | {x['first_floor']}-{x['last_floor']} | {', '.join(x['roles'] or [])} |")
    w("")

    w("## Where each role dies (sets with deaths)")
    w("| set | role | floors | deaths | installs | avg min HP |")
    w("|---|---|---|---|---|---|")
    for x in d.get("deathsByBracket", []):
        w(f"| {x['bracket']}-{x['bracket'] + 9} | {x['role']} | {x['floors']} | {x['deaths']} | {x['installs']} | {pct(x['avg_min_hp'])} |")
    w("")

    w("## Pace of the title run (median floor, all installations)")
    w("| set | installs | median floor | timeouts |")
    w("|---|---|---|---|")
    for x in d.get("slowSets", []):
        w(f"| {x['bracket']}-{x['bracket'] + 9} | {x['installs']} | {x['median_floor_seconds']}s | {x['timeouts']} |")
    w("")

    w("## Shared knowledge the plugin downloads (agreed by several installations)")
    hits = sorted((k.get("hits") or {}).items(), key=lambda kv: -kv[1]["share"])
    w(f"Casts that hurt ({len(hits)}):")
    for name, h in hits[:30]:
        w(f"- {name}: {pct(h['share'])} of max HP ({h['installs']} installs)")
    mobs = sorted((k.get("mobs") or {}).items(), key=lambda kv: -kv[1]["deaths"])
    w(f"\nDangerous monsters by base id ({len(mobs)}):")
    for mid, m in mobs[:30]:
        w(f"- {mid}: {m['deaths']} deaths across {m['killedInstalls']} installs, median min HP {pct(m['minHp'])}, roles {', '.join(m['roles'] or [])}")
    arms = k.get("arms") or []
    w(f"\nPlay styles with enough votes: {len(arms)}")
    for a in sorted(arms, key=lambda a: (a["bracket"], a["role"], a["arm"]))[:60]:
        w(f"- {a['role']} floors {a['bracket'] * 10 + 1}-{a['bracket'] * 10 + 10} {a['arm']}: {a['n']} floors, {a['deaths']} deaths, {a['seconds']}s, min HP {pct(a['minHp'])} ({a['installs']} installs)")
    w("")

    text = "\n".join(out)
    OUT.parent.mkdir(exist_ok=True)
    OUT.write_text(text, encoding="utf-8")
    sys.stdout.reconfigure(encoding="utf-8")
    print(text)
    print(f"\nWritten to {OUT}")


if __name__ == "__main__":
    main()
