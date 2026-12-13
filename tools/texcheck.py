"""Every texture the mod ships is used, and none is an identical copy of another.

Looks through every asset json (blocktypes, itemtypes, entities, shapes, patches, config, lang) and the C# sources for
the texture paths they name, and through assets/backrooms/textures for the PNGs. A texture is used if some file names
it, exactly or through a variant pattern ("block/52/wall-{colour}", "block/foo*"); a pattern counts every texture it
could match, so this errs on the side of keeping a texture. Two textures are copies if their files are byte for byte
the same: the game loads each into the atlas on its own, so a copy costs atlas space and download for nothing.

usage: python tools/texcheck.py            exit 1 if a texture is unused or a copy
       python tools/texcheck.py --report   also list where each copy is named
"""
import collections
import hashlib
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(REPO, "assets")
TEXROOT = os.path.join(ASSETS, "backrooms", "textures")
DOMAIN = "backrooms"

STR = re.compile(r'"((?:[^"\\\n]|\\.)*)"')  # every string, even "" and "*", or the quotes pair up wrongly after one
TOKEN = re.compile(r"[A-Za-z0-9_:{}*.\-]+(?:/[A-Za-z0-9_:{}*.\-]+)+/?")


def textures():
    """{"block/52/foo": (relative path, bytes)} for every texture of the mod."""
    out = {}
    for dp, _, fs in os.walk(TEXROOT):
        for f in fs:
            if f.lower().endswith(".png"):
                p = os.path.join(dp, f)
                rel = os.path.relpath(p, TEXROOT).replace("\\", "/")
                out[rel[:-4].lower()] = rel
    return out


def normalise(s, file_domain):
    """The texture path a string names (without domain, "textures/" or ".png"), or None if it cannot be one of ours."""
    s = s.strip().lower().replace("\\", "/")
    if ":" in s:
        dom, s = s.split(":", 1)
        if dom != DOMAIN:
            return None
    elif file_domain != DOMAIN:
        return None
    if s.startswith("textures/"):
        s = s[len("textures/"):]
    if s.endswith(".png"):
        s = s[:-4]
    if "/" not in s:
        return None
    return s


def to_regex(s):
    rx = re.escape(s)
    rx = re.sub(r"\\\{[^}]*\\\}", "[^/]*", rx)  # {variant} or C# {expression}
    return rx.replace(r"\*", ".*")


def sources():
    """(path, domain) of every file that may name a texture."""
    for dom in os.listdir(ASSETS):
        base = os.path.join(ASSETS, dom)
        if not os.path.isdir(base):
            continue
        for dp, _, fs in os.walk(base):
            if os.path.abspath(dp).startswith(os.path.abspath(TEXROOT)):
                continue
            for f in fs:
                if f.endswith((".json", ".json5")):
                    yield os.path.join(dp, f), dom
    for dp, _, fs in os.walk(os.path.join(REPO, "src")):
        for f in fs:
            if f.endswith(".cs"):
                yield os.path.join(dp, f), DOMAIN


def references():
    """(exact paths -> files naming them, [(regex, pattern, file)])"""
    exact, patterns = collections.defaultdict(set), []
    for path, dom in sources():
        try:
            text = open(path, encoding="utf-8-sig", errors="replace").read()
        except OSError:
            continue
        rel = os.path.relpath(path, REPO).replace("\\", "/")
        # Quoted strings, and as a second net every path-like run of characters (a stray quote in a comment or a C#
        # char literal would otherwise pair the quotes wrongly for the rest of a line)
        found = [m.group(1) for m in STR.finditer(text)] + TOKEN.findall(text)
        for raw in dict.fromkeys(found):
            s = normalise(raw, dom)
            if s is None:
                continue
            if "{" in s or "*" in s:
                # (a pattern names a texture only under a fixed top folder: "{0}/{1}/{2}" in C# is not one)
                if re.search(r"[{*]", s.split("/", 1)[0]):
                    continue
                patterns.append((re.compile("^" + to_regex(s) + "$"), s, rel))
            else:
                exact[s].add(rel)
            # C#: "block/52/wall-" + colour
            if path.endswith(".cs") and (s.endswith("/") or s.endswith("-")):
                patterns.append((re.compile("^" + re.escape(s) + ".*$"), s + "...", rel))
    return exact, patterns


def main():
    report = "--report" in sys.argv
    tex = textures()
    exact, patterns = references()
    # (one regex for the lot, to test six thousand names quickly)
    every = re.compile("|".join("(?:%s)" % p.pattern for p, _, _ in patterns)) if patterns else None

    unused = sorted(rel for key, rel in tex.items() if key not in exact and not (every and every.match(key)))

    groups = collections.defaultdict(list)
    for key, rel in tex.items():
        with open(os.path.join(TEXROOT, rel), "rb") as fh:
            groups[hashlib.sha1(fh.read()).hexdigest()].append(key)
    copies = sorted(sorted(g) for g in groups.values() if len(g) > 1)

    print("[texcheck] %d textures; %d named by no file; %d sets of identical copies (%d extra files)" % (
        len(tex), len(unused), len(copies), sum(len(g) - 1 for g in copies)))
    for rel in unused:
        print("[unused] textures/" + rel)
    for g in copies:
        print("[copies] " + ", ".join(g))
        if report:
            for key in g:
                named = sorted(exact.get(key, ()))
                pats = sorted({"%s (%s)" % (s, f) for rx, s, f in patterns if rx.match(key)})
                print("    %s\n        exact: %s\n        patterns: %s" % (key, ", ".join(named) or "-", "; ".join(pats) or "-"))
    return 1 if unused or copies else 0


if __name__ == "__main__":
    sys.exit(main())
