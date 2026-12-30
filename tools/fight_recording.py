"""Reads the fight recordings DeepDungeonCore writes (src/Learning/FightRecording.cs has the format).

    python tools/fight_recording.py <file.zip | file.ddf | the plugin's fights/*.json>    what's in them, in short
"""
import base64, brotli, collections, json, struct, sys, zipfile

MAX_PLAIN = 2 * 1024 * 1024  # the plugin stops at 1 MB: more is no recording of ours
KINDS = {1: "actor", 2: "move", 3: "cast", 4: "cast_end", 5: "hp", 6: "status_on", 7: "status_off", 8: "dead", 9: "combat", 10: "on_us", 11: "end", 12: "hit", 13: "act", 14: "state", 15: "choice"}
STATE = ("level", "weapon", "armor", "instant_potions", "regen_potions", "potion_in", "set_seconds", "passage")
FLAGS = ("rampart", "big_defensive", "invulnerable", "items_blocked", "heading_out", "traps_known")
GIVES_BACK = {89: .7, 3832: .6}  # Vengeance and Damnation: how much of a hit they let through
CHOICES = {1: "pull", 2: "rest", 3: "pomander", 4: "stone", 5: "pull_in"}


def decompress(data):
    """Anyone can send the site a file: one that would unpack to gigabytes stops here."""
    unpack, plain = brotli.Decompressor(), bytearray()
    for i in range(0, len(data), 256):
        plain += unpack.process(data[i:i + 256])
        if len(plain) > MAX_PLAIN:
            raise ValueError("too big to be a recording")
    if not unpack.is_finished():
        raise ValueError("cut short")
    return bytes(plain)


def without_given_back(events):
    """Up to format 3 the damage Vengeance gives back to the attacker was added to ours. Where a hit under it isn't smaller than the same
    one without, it's put at what gets through; with nothing to compare it to, it stays."""
    plain, under, up = collections.defaultdict(list), [], {}
    for i, e in enumerate(events):
        if e[1] == "status_on" and e[2] == 0 and e[3] in GIVES_BACK: up[e[3]] = e[0] + (e[4] or float("inf"))
        elif e[1] == "status_off" and e[2] == 0: up.pop(e[3], None)
        elif e[1] == "hit":
            now = [s for s, until in up.items() if until > e[0]]
            if now: under.append((i, GIVES_BACK[now[0]]))
            else:
                for key in ((e[2], e[3]), e[3]): plain[key].append(e[4])
    for i, through in under:
        t, kind, who, action, damage = events[i]
        usual = plain.get((who, action)) or plain.get(action)
        if not usual: continue
        usual = sum(usual) / len(usual)
        if damage > usual * (through + .15): events[i] = (t, kind, who, action, round(usual * through))


def read(data):
    """(territory, our max HP, [(seconds, kind, who, fields...)]). Who: 0 is us, the monsters count from 1."""
    if data[:3] != b"DDF" or data[3] not in (1, 2, 3, 4):
        raise ValueError("not a recording of a known format")
    plain, at = decompress(data[4:]), 0

    def number():
        nonlocal at
        value = shift = 0
        while True:
            byte = plain[at]
            at += 1
            value |= (byte & 127) << shift
            if byte < 128:
                return value
            shift += 7

    def fixed(form):
        nonlocal at
        values = struct.unpack_from("<" + form, plain, at)
        at += struct.calcsize("<" + form)
        return values

    def spot():
        x, z = fixed("hh")
        return x / 10, z / 10

    territory, max_hp, tenths, events = number(), number(), 0, []
    while at < len(plain):
        kind = KINDS[fixed("B")[0]]
        tenths += number()
        who = number()
        if kind == "actor":
            fields = (*fixed("B"), number(), number(), number(), fixed("B")[0] / 10)  # kind, name id, base id, max HP, hitbox
        elif kind == "move":
            fields = (*spot(), fixed("B")[0])  # x, z, facing in 1/256 of a turn
        elif kind == "cast":
            fields = (number(), number() / 10, fixed("B")[0], *spot())  # action, seconds, facing, where it's aimed (up to format 3: where the caster looked, and 0, 0 if not at the ground)
        elif kind == "hp":
            fields = (fixed("B")[0] / 255,)
        elif kind == "status_on":
            fields = (number(), number() / 10)  # on a monster (format 4 on) only what holds it back: stuns, sleep, binds, slows; from 31/12/2026 Evasion Up too
        elif kind == "status_off":
            fields = (number(),)
        elif kind == "hit":
            fields = (number(), number())  # action, damage; who 0: not from a monster we saw (format 2 on)
        elif kind == "act":
            fields = (fixed("B")[0], number())  # 1 a skill or 2 an item, its id (format 2 on)
        elif kind == "state":  # what there was to decide with (format 3 on)
            state = {name: number() for name in STATE}
            flags, held = fixed("B")[0], number()
            state |= {name: bool(flags >> i & 1) for i, name in enumerate(FLAGS)}
            state["pomanders"] = {i: held >> 2 * i & 3 for i in range(32) if held >> 2 * i & 3}  # by the Pomander enum's number
            state["stones"] = fixed("BBB")
            fields = (state,)
        elif kind == "choice":  # what was decided (format 3 on)
            fields = (CHOICES[fixed("B")[0]], number())
        elif kind in ("combat", "on_us", "end"):
            fields = (bool(fixed("B")[0]),)
        else:
            fields = ()
        events.append((tenths / 10, kind, who, *fields))
    if not events or events[-1][1] != "end":
        raise ValueError("no end")
    if data[3] < 4: without_given_back(events)
    return territory, max_hp, events


def open_all(path):
    """(name, recording's bytes) for each one in a file."""
    if path.endswith(".zip"):
        with zipfile.ZipFile(path) as z:
            for name in z.namelist():
                if name.endswith(".ddf"):
                    yield name, z.read(name)
    elif path.endswith(".json"):
        with open(path, encoding="utf-8") as f:
            w = json.load(f)
        yield f"floor {w['Floor']} {w['Job']}", base64.b64decode(w["Data"])
    else:
        with open(path, "rb") as f:
            yield path, f.read()


if __name__ == "__main__":
    for path in sys.argv[1:]:
        for name, data in open_all(path):
            territory, max_hp, events = read(data)
            counts = collections.Counter(e[1] for e in events)
            lowest = min((e[3] for e in events if e[1] == "hp" and e[2] == 0), default=1)
            print(f"{name}: {len(data) / 1024:.1f} KB, territory {territory}, {events[-1][0]:.0f} s, max HP {max_hp}, "
                  f"lowest {lowest:.0%}{', died' if events[-1][3] else ''}; {dict(counts)}")
