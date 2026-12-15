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
import os
import re

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
A = os.path.join(REPO, "assets", "backrooms")
SKIP = {"corpse", "corpse-bones"}


def read(p):
    return open(p, encoding="utf-8-sig").read()


def bbox(elements, acc):
    for e in elements:
        for i in range(3):
            acc[0][i] = min(acc[0][i], e["from"][i])
            acc[1][i] = max(acc[1][i], e["to"][i])
        bbox(e.get("children", []), acc)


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
        extent = 24.0
        if os.path.exists(p):
            s = json.loads(re.sub(r"(?m)^\s*//.*$", "", read(p)))
            codes = list(s.get("textures", {}).keys()) or codes
            # (and every code a face uses: the seraph-based shapes' faces say #seraph, which the entity fills from its skin)
            codes += [c for c in sorted(set(re.findall(r'"texture"\s*:\s*"#([^"]+)"', read(p)))) if c not in codes]
            acc = [[1e9] * 3, [-1e9] * 3]
            bbox(s.get("elements", []), acc)
            extent = max(acc[1][i] - acc[0][i] for i in range(3))
        textures[key] = {c: {"base": tex} for c in codes}
        k = round(max(0.12, min(2.5, 33.0 / max(extent, 1.0))), 2)
        gui[key] = {"rotate": True, "translation": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 4, "y": -59, "z": -180},
                    "origin": {"x": 0.5, "y": 0.5, "z": 0.5}, "scale": k}
        tp[key] = {"translation": {"x": -0.5, "y": -0.4, "z": -0.6}, "rotation": {"x": 0, "y": 90, "z": -100}, "scale": round(k * 0.5, 2)}
        ground[key] = {"translation": {"x": 0, "y": 0, "z": 0}, "rotation": {"x": 0, "y": 0, "z": 0}, "origin": {"x": 0.5, "y": 0, "z": 0.5}, "scale": round(k * 1.2, 2)}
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
