"""Pre-flight for a client rig scenario: finds what would otherwise "pass" an hour-long run while doing nothing, or be cut off.

    python tools/clientrig/scenariocheck.py <scenario.yaml> [more scenarios]      (exit 1 on any error; rig.py runs this itself)

  - unknown step kinds and malformed steps (rig.py's own validate())
  - a `bot:` line whose first word is not a verb ShotBot.cs implements (ShotBot logs "unknown command" and the step still passes),
    and use / drop / lookat with the wrong arguments
  - entity codes in `/backrooms encounter <code>` and `/entity spawn <code>` lines (cmd:, server:, bot: cmd / qcmd / cmdseq) that
    no entity of assets/backrooms/entities has (the game answers "ok" or "No such entity" in chat and the shot is empty)
  - a run time estimate; a warning above 24 minutes, because rig-locked.sh stops a run after 25 (exit 124, no report)
Ported from the Real World mod's tools/clientrig/scenariocheck.py.
"""
import fnmatch
import itertools
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
SHOTBOT_SRC = os.path.join(REPO, "tools", "shotbot", "ShotBot.cs")
ENTITIES = os.path.join(REPO, "assets", "backrooms", "entities")

LIMIT_MIN = 24     # rig-locked.sh stops a run after 25 minutes
STARTUP_S = 240    # server, client and world load before the first step (the A mod measured 2.3 to 8.5 minutes under load)


def shotbot_verbs():
    """The verbs ShotBot.cs implements (its `case "verb":` lines)."""
    with open(SHOTBOT_SRC, encoding="utf-8", errors="replace") as f:
        return set(re.findall(r'^\s*case "(\w+)":', f.read(), re.M))


def check_bot_line(text, verbs):
    """The problem with one `bot:` line's verb and arguments, or None."""
    parts = text.split()
    if not parts:
        return "empty bot line"
    v, args = parts[0], parts[1:]
    if v not in verbs:
        return f"unknown ShotBot verb '{v}' (it would be logged as 'unknown command' and the step still pass)"
    num = lambda a: re.fullmatch(r"-?\d+(\.\d+)?", a) is not None
    if v == "use" and args and not num(args[0]):
        return "use takes <ms> [hotkeys...], e.g. use 300 sprint"
    if v == "drop" and args and (len(args) > 1 or not num(args[0])):
        return "drop takes an optional count, e.g. drop 2"
    if v == "cmdseq" and (not args or not num(args[0])):
        return "cmdseq takes <gap ms> /a || /b"
    return None


def _load_json(path):
    with open(path, encoding="utf-8-sig") as f:
        text = f.read()
    try:
        return json.loads(text)
    except ValueError:
        import json5   # an entity file with a comment in it
        return json5.loads(text)


def entity_codes():
    """Every code a backrooms entity file gives (variantgroups expanded: deathmoth + gender male/female = deathmoth-male, ...)."""
    codes = set()
    for dp, _, fs in os.walk(ENTITIES):
        for f in fs:
            if not f.endswith(".json"):
                continue
            try:
                ent = _load_json(os.path.join(dp, f))
            except Exception:  # noqa: BLE001  (somebody else's finding: the game reports a broken entity file itself)
                continue
            base = ent.get("code") if isinstance(ent, dict) else None
            if not isinstance(base, str):
                continue
            groups = [[str(s) for s in g.get("states") or []] for g in ent.get("variantgroups") or [] if "states" in g]
            codes.update("-".join([base, *c]) for c in itertools.product(*groups)) if groups else codes.add(base)
    return codes


ENCOUNTER = re.compile(r"/backrooms\s+encounter\s+(\S+)")
SPAWN = re.compile(r"/entity\s+spawn(?:at)?\s+(\S+)")


def commands_of(kind, text):
    """The chat/console lines a step sends: cmd:/server: text, bot: cmd /qcmd, bot: cmdseq's `||` chain."""
    if kind in ("cmd", "server"):
        return [text]
    if kind == "bot":
        v, _, rest = text.partition(" ")
        if v in ("cmd", "qcmd"):
            return [rest]
        if v == "cmdseq":
            return [c.strip() for c in rest.partition(" ")[2].split("||")]
    return []


def check_entities(steps, codes):
    problems = []
    for n, st in enumerate(steps, 1):
        if not isinstance(st, dict):
            continue
        kind, text = next(((k, v) for k, v in st.items() if k not in ("timeout", "known")), (None, None))
        for line in commands_of(kind, "" if text is None else str(text)):
            for rx, what in ((ENCOUNTER, "encounter"), (SPAWN, "spawn")):
                for m in rx.finditer(line):
                    code = m.group(1).strip("'\"")
                    domain, _, name = code.rpartition(":")
                    if domain not in ("", "backrooms"):
                        continue   # another mod's or the game's entity: not ours to check
                    if what == "spawn" and not domain and not any(fnmatch.fnmatchcase(c, name) for c in codes):
                        continue   # `/entity spawn wolf-male`: a vanilla entity (the game's domain is the default)
                    if not any(fnmatch.fnmatchcase(c, name) for c in codes):
                        problems.append(f"step {n}: no backrooms entity '{name}' ({what}): {line.strip()[:120]}")
    return problems


def estimate_seconds(steps):
    """Rough run time: the costs the rig's reports show (a bot command about 1 s, a cmd with its reply wait 2 s, a shot 5 s, a ready 3.5 s,
    sleeps as written), a showcase at 8 spots. Only meant to warn before a run the 25-minute limit would cut."""
    total = STARTUP_S
    for st in steps:
        if not isinstance(st, dict):
            continue
        kind, text = next(((k, v) for k, v in st.items() if k not in ("timeout", "known")), (None, None))
        text = "" if text is None else str(text)
        if kind == "sleep":
            total += float(text) / 1000 if re.fullmatch(r"\d+(\.\d+)?", text.strip()) else 0.5
        elif kind == "shot":
            total += 5.0
        elif kind == "showcase":
            total += 8 * 22
        elif kind == "nearest_gate":
            total += 25
        elif kind == "cmd":
            total += 2.5
        elif kind == "bot":
            parts = text.split()
            verb = parts[0] if parts else ""
            if verb == "ready":
                total += 3.5
            elif verb in ("wait", "hold", "use"):
                total += (float(parts[1]) / 1000 if len(parts) > 1 and re.fullmatch(r"\d+(\.\d+)?", parts[1]) else 1) + 1.0
            elif verb == "cmdseq":
                total += 1.1 + 0.3 * text.count("||")
            else:
                total += 1.0
        elif kind in ("server", "face", "expect_chat", "expect_log"):
            total += 1.5
        else:
            total += 0.3
    return total


def check(steps, validate, verbs=None, codes=None):
    """(errors, warnings) for a parsed scenario; `validate` is rig.py's validate(steps) (step kinds, shot names)."""
    verbs = verbs or shotbot_verbs()
    errors = list(validate(steps))
    for n, st in enumerate(steps, 1):
        if isinstance(st, dict) and isinstance(st.get("bot"), (str, int)):
            problem = check_bot_line(str(st["bot"]), verbs)
            if problem:
                errors.append(f"step {n}: {problem}: bot: {st['bot']}")
    errors += check_entities(steps, entity_codes() if codes is None else codes)
    warnings = []
    est = estimate_seconds(steps) / 60
    if est > LIMIT_MIN:
        warnings.append(f"estimated run time {est:.0f} min; the limit is 25 min (exit 124, no report). Split the scenario into two files")
    return errors, warnings, est


def main():
    sys.path.insert(0, HERE)
    import rig   # (load_scenario and validate; scenariocheck stays a thin layer over them)
    bad = 0
    for path in (sys.argv[1:] or sys.exit(__doc__)):
        try:
            meta, steps = rig.load_scenario(path)
        except Exception as e:  # noqa: BLE001  (a YAML error: say which file, go on with the others)
            print(f"{path}: ERROR does not parse: {str(e).splitlines()[0][:150]} {str(e).splitlines()[-3:-2]}")
            bad += 1
            continue
        errors, warnings, est = check(steps, rig.validate)
        for e in errors:
            print(f"{path}: ERROR {e}")
        for w in warnings:
            print(f"{path}: WARNING {w}")
        print(f"scenariocheck {path}: {len(steps)} steps, {len(errors)} error(s), estimated {est:.0f} min")
        bad += len(errors)
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
