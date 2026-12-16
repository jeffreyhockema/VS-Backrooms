#!/usr/bin/env python3
"""gen_creature_items: the creative-inventory spawn items, one per creature (assets/backrooms/itemtypes/creature/creature.json).

The game's ItemCreature (here its subclass BackroomsCreature, src/Entities/ItemBackroomsCreature.cs: it prepares the creature so it stays) spawns the entity named by the item code (creature-<entity code>) where a block is clicked.
This reads every entity in assets/backrooms/entities, takes its shape and texture, and writes one item type with a
variant per creature, shown in the 'creatures' and 'general' tabs. Names reuse the entity names (item-creature-<code>).
Not spawnable by hand: corpse and corpse-bones (a body is made by a death, it is no creature to place).

    bash tools/locked.sh run python tools/gen_creature_items.py
"""
import glob
import json
import math
import os
import re

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
A = os.path.join(REPO, "assets", "backrooms")
SKIP = {"corpse", "corpse-bones"}


def read(p):
    return open(p, encoding="utf-8-sig").read()


def _rot(axis, deg):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    return {"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "y": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis]


def _mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def _app(m, v):
    return [sum(m[i][k] * v[k] for k in range(3)) for i in range(3)]


def corners(elements, m=None, t=None, out=None):
    """Every element's eight corners where the shape puts them at rest: a child is placed from its parent's from and
    turns with it, and each element turns about its rotationOrigin."""
    m = m or [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
    t = t or [0.0, 0.0, 0.0]
    out = [] if out is None else out
    for e in elements:
        r = [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
        for ax in "xyz":
            if e.get("rotation" + ax.upper()):
                r = _mul(r, _rot(ax, e["rotation" + ax.upper()]))
        o = e.get("rotationOrigin") or [0, 0, 0]
        m2 = _mul(m, r)
        ro = _app(r, o)
        t2 = [a + b for a, b in zip(_app(m, [o[i] - ro[i] for i in range(3)]), t)]
        f, to = e["from"], e["to"]
        for x in (f[0], to[0]):
            for y in (f[1], to[1]):
                for z in (f[2], to[2]):
                    out.append([a + b for a, b in zip(_app(m2, [x, y, z]), t2)])
        corners(e.get("children", []), m2, [a + b for a, b in zip(_app(m2, f), t2)], out)
    return out


GUI_ROT = {"x": 4, "y": -59, "z": -180}  # (the game's own wolf item turns its wolf so)
GUI_TILT = 35  # (a flat creature, far wider than tall: the moths, the arm, the snakes: tipped toward you so its back shows)
GUI_FILL = 26.0  # how many shape units across the slot is drawn at scale 1 (the game's wolf: about 22 units across at 1.16)


def framing(elements):
    """(centre in block units, floor in block units, size across the slot as the GUI turns it, largest side, the GUI
    rotation) of the shape at rest."""
    pts = corners(elements)
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    c = [(lo[i] + hi[i]) / 2 for i in range(3)]
    rot = dict(GUI_ROT)
    if hi[1] - lo[1] < 0.4 * max(hi[0] - lo[0], hi[2] - lo[2]):
        rot["x"] = GUI_TILT
    turn = _mul(_rot("x", rot["x"]), _rot("y", rot["y"]))
    seen = [_app(turn, [p[i] - c[i] for i in range(3)]) for p in pts]
    across = max(max(v[0] for v in seen) - min(v[0] for v in seen), max(v[1] for v in seen) - min(v[1] for v in seen))
    return [v / 16 for v in c], lo[1] / 16, across, max(hi[i] - lo[i] for i in range(3)), rot


def shape_file(base):
    dom, _, path = base.rpartition(":")
    if dom in ("", "backrooms"):
        return os.path.join(A, "shapes", path + ".json")
    return os.path.join("G:/Games/Vintagestory/assets/survival/shapes", path + ".json")  # game: shapes live in survival


def main():
    types = {}  # item type -> (shape base, texture base)
    for f in sorted(glob.glob(os.path.join(A, "entities", "**", "*.json"), recursive=True)):
        if os.sep + "projectile" + os.sep in f:
            continue
        text = read(f)
        code = re.search(r'"?code"?\s*:\s*"([^"]+)"', text).group(1)
        if code in SKIP:
            continue
        if code == "deathmoth":
            for g in ("male", "female"):
                types["deathmoth-" + g] = ("backrooms:entity/deathmoth-" + g, "backrooms:entity/deathmoth-" + g)
            continue
        shape = re.search(r'"?shape"?\s*:\s*\{\s*"?base"?\s*:\s*"([^"]+)"', text).group(1)
        tex = re.search(r'"?texture"?\s*:\s*\{\s*"?base"?\s*:\s*"([^"]+)"', text).group(1)
        if code == "wanderer":
            types["wanderer-male"] = (shape, "game:entity/humanoid/villagerbody/skin/normal14")
        else:
            types[code] = (shape, tex)
    shapes, textures, gui, tp, ground = {}, {}, {}, {}, {}
    for t, (shape, tex) in sorted(types.items()):
        key = "creature-" + t
        shapes[key] = {"base": shape}
        codes = ["skin"]
        p = shape_file(shape)
        centre, floor, across, side, rot = [0.5, 0.5, 0.5], 0.0, 24.0, 24.0, dict(GUI_ROT)
        if os.path.exists(p):
            s = json.loads(re.sub(r"(?m)^\s*//.*$", "", read(p)))
            codes = list(s.get("textures", {}).keys()) or codes
            # (and every code a face uses: the seraph-based shapes' faces say #seraph, which the entity fills from its skin)
            codes += [c for c in sorted(set(re.findall(r'"texture"\s*:\s*"#([^"]+)"', read(p)))) if c not in codes]
            centre, floor, across, side, rot = framing(s.get("elements", []))
        textures[key] = {c: {"base": tex} for c in codes}
        # In the slot: turned as the game's wolf is (a flat one tipped toward you), about its own middle, as big as the slot holds
        k = round(max(0.05, min(4.0, GUI_FILL / max(across, 1.0))), 3)
        o = {"x": round(centre[0], 3), "y": round(centre[1], 3), "z": round(centre[2], 3)}
        gui[key] = {"rotate": True, "translation": {"x": 0, "y": 0, "z": 0}, "rotation": rot, "origin": o, "scale": k}
        # In the hand and on the ground: about a block at most at its longest
        g = round(max(0.05, min(1.2, 20.0 / max(side, 1.0))), 3)
        tp[key] = {"translation": {"x": -0.5, "y": -0.4, "z": -0.6}, "rotation": {"x": 0, "y": 90, "z": -100}, "origin": o, "scale": round(g * 0.6, 3)}
        ground[key] = {"translation": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0},
                       "origin": {"x": o["x"], "y": round(floor, 3), "z": o["z"]}, "scale": g}
    item = {
        "code": "creature",
        "class": "BackroomsCreature",
        "maxstacksize": 64,
        "variantgroups": [{"code": "type", "states": sorted(types)}],
        "creativeinventory": {"general": ["*"], "items": ["*"], "creatures": ["*"]},
        "materialDensity": 600,
        "heldTpIdleAnimation": "holdunderarm",
        "shapeByType": shapes,
        "texturesByType": textures,
        "guiTransformByType": gui,
        "tpHandTransformByType": tp,
        "groundTransformByType": ground,
        "attributes": {"handbook": {"exclude": True}},
    }
    out = os.path.join(A, "itemtypes", "creature", "creature.json")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(json.dumps(item, indent="\t") + "\n")
    print("wrote", out, len(types), "creatures")


if __name__ == "__main__":
    main()
