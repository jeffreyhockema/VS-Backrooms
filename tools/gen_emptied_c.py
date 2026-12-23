"""Emptied (searched) looks for the props of the newer levels, part C: Levels 14, 15, 36, 188, 3999, 52, 974, Level !
(run-), The End (end-), 120 and 47.

Run: bash tools/locked.sh run python tools/gen_emptied_c.py   (re-runnable and deterministic; reads the original shapes
and blocktypes, writes only new files, and merges its lang lines into en.json, es-419.json and es-es.json, each directly
after the original block's own name)

A searched prop turns into its emptied block (config/searchables.json "emptied", src/Salvage/SearchSystem.cs). Each one
here is the original blocktype with a new code (the base name + "bare", no new hyphen: l14-cabinet -> l14-cabinetbare),
its shapes changed to show it has been gone through, and its drops cut to the original's material rows (what
searchables.json counts as material: planks, brackets, wire, cloth...), never its contents. Only the variants a search
can swap are kept (the part or kind that carries the loot; every rotation); the variant groups stay, so the table's
emptied code copies the full block's variants ({part}, {kind}, {side}...). A two-part prop's other part is not swapped
by the search: each emptied part here is drawn to stand under (or over) the other part as it was; except a part with
nothing of its own to find that has an emptied block here (the wardrobe's upper half), which follows the part searched.

Following tools/gen_stripped.py (its helpers are used here).
"""
import copy
import fnmatch
import itertools
import json
import math
import os
import random
import sys

from PIL import Image, ImageEnhance

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import emptied_owned  # noqa: E402
import gen_stripped as gs  # noqa: E402

ASSETS = gs.ASSETS
r = gs.r
box = gs.box
GEN = "tools/gen_emptied_c.py"


# ---------------------------------------------------------------- element helpers


def els_of(base):
    return copy.deepcopy(base["elements"])


def by_name(els, name):
    for e in els:
        if e["name"] == name:
            return e
    raise KeyError(name)


def drop(els, *prefixes):
    """The elements whose names start with none of the prefixes."""
    return [e for e in els if not e["name"].startswith(tuple(prefixes))]


def drop_names(els, *names):
    gone = set(names)
    missing = gone - {e["name"] for e in els}
    assert not missing, missing
    return [e for e in els if e["name"] not in gone]


def take(els, names):
    """(the named elements, the rest), in their order; every name must be there."""
    names = list(names)
    got = [e for e in els if e["name"] in names]
    assert len(got) == len(names), (names, [e["name"] for e in got])
    return got, [e for e in els if e["name"] not in names]


def shift(e, dx=0.0, dy=0.0, dz=0.0):
    d = (dx, dy, dz)
    e["from"] = [r(e["from"][i] + d[i]) for i in range(3)]
    e["to"] = [r(e["to"][i] + d[i]) for i in range(3)]
    if "rotationOrigin" in e:
        e["rotationOrigin"] = [r(e["rotationOrigin"][i] + d[i]) for i in range(3)]
    return e


def group(name, children, origin, rx=0, ry=0, rz=0):
    """A faceless element at the origin turning its children (placed as they were) about `origin`, as the tipped office
    chair does: a door on its hinge, a lid, a fallen plush, whatever already had a turn of its own."""
    g = {"name": name, "from": [0, 0, 0], "to": [0, 0, 0], "faces": {}, "rotationOrigin": [r(v) for v in origin]}
    for k, v in (("rotationX", rx), ("rotationY", ry), ("rotationZ", rz)):
        if v:
            g[k] = v
    g["children"] = children
    return g


def swing(els, names, name, origin, rx=0, ry=0, rz=0):
    """The named elements turned together about `origin` (a door on its hinge, a lid)."""
    parts, rest = take(els, names)
    return rest + [group(name, parts, origin, rx, ry, rz)]


def faces_only(e, keep):
    e["faces"] = {k: v for k, v in e["faces"].items() if k in keep}
    return e


def retex(e, key, faces=None):
    """Every face of e (or only `faces`) drawn with texture key `key`."""
    for f, info in e["faces"].items():
        if faces is None or f in faces:
            info["texture"] = "#" + key
    return e


def plate(name, frm, to, key, face):
    """A one-sided sheet: the dark inside where a door or drawer was, a stain."""
    e = box(name, frm, to, key, faces=[face])
    return e


def tray(name, x1, x2, y1, y2, z1, z2, inside, outside, t=0.3):
    """A drawer's box behind its front: bottom, two sides and a back, `inside` facing in. z1..z2 is its depth."""
    return [
        box(name + "Bottom", (x1, y1, z1), (x2, y1 + t, z2), outside, up=inside),
        box(name + "SideW", (x1, y1 + t, z1), (x1 + t, y2, z2), outside, sides={"east": inside}),
        box(name + "SideE", (x2 - t, y1 + t, z1), (x2, y2, z2), outside, sides={"west": inside}),
        box(name + "Back", (x1 + t, y1 + t, z2 - t), (x2 - t, y2, z2), outside, sides={"north": inside}),
    ]


def pull(els, front, others, dz, inside, outside, depth=None, inset=0.35):
    """Pulls the drawer whose front element is `front` (with `others`: its pull, label...) out by dz (negative: towards
    the north), and puts its open tray behind the front."""
    parts, rest = take(els, [front] + list(others))
    for p in parts:
        shift(p, dz=dz)
    f = by_name(parts, front)
    (x1, y1, z1), (x2, y2, z2) = f["from"], f["to"]
    depth = depth or abs(dz) + 1.5
    if dz < 0:  # the front faces north: the tray runs back from its back face
        zs = (z2, z2 + depth)
    else:
        zs = (z1 - depth, z1)
    return rest + parts + tray(front + "Tray", x1 + inset, x2 - inset, y1 + 0.2, y2 - 0.5, zs[0], zs[1], inside, outside)


def hollow(name, x1, y1, z1, x2, y2, z2, outside, inside, t=0.5, top=False, front=False):
    """A box's walls with their insides drawn: bottom, back (south), sides, and a top and front if asked."""
    out = [
        box(name + "Bottom", (x1, y1, z1), (x2, y1 + t, z2), outside, up=inside),
        box(name + "Back", (x1, y1 + t, z2 - t), (x2, y2, z2), outside, sides={"north": inside}),
        box(name + "SideW", (x1, y1 + t, z1), (x1 + t, y2, z2 - t), outside, sides={"east": inside}),
        box(name + "SideE", (x2 - t, y1 + t, z1), (x2, y2, z2 - t), outside, sides={"west": inside}),
    ]
    if top:
        out.append(box(name + "Top", (x1, y2 - t, z1), (x2, y2, z2 - t), outside, down=inside))
    if front:
        out.append(box(name + "Front", (x1 + t, y1 + t, z1), (x2 - t, y2, z1 + t), outside, sides={"south": inside}))
    return out


def open_carton(name, x1, z1, x2, z2, h, side, inside, y0=0.0, t=0.35, flaps=(38, 38, 52, -52)):
    """An open cardboard box, its flaps folded out (as gen_stripped's cardboard)."""
    els = [
        box(name + "Bottom", (x1, y0 + 0.01, z1), (x2, y0 + t, z2), inside, sides=side, down=side),
        box(name + "WallN", (x1, y0 + t, z1), (x2, y0 + h, z1 + t), side, sides={"south": inside}),
        box(name + "WallS", (x1, y0 + t, z2 - t), (x2, y0 + h, z2), side, sides={"north": inside}),
        box(name + "WallW", (x1, y0 + t, z1 + t), (x1 + t, y0 + h, z2 - t), side, sides={"east": inside}),
        box(name + "WallE", (x2 - t, y0 + t, z1 + t), (x2, y0 + h, z2 - t), side, sides={"west": inside}),
    ]
    fl, top = 0.2, y0 + h
    dn, ds, dw, de = flaps
    ln = min(3.2, (z2 - z1) * 0.45)
    lw = min(3.2, (x2 - x1) * 0.45)
    if dn:
        els.append(box(name + "FlapN", (x1, top, z1 - ln), (x2, top + fl, z1), inside, sides=side, down=side, rot=(-dn, 0, 0), origin=[0, top, z1]))
    if ds:
        els.append(box(name + "FlapS", (x1, top, z2), (x2, top + fl, z2 + ln), inside, sides=side, down=side, rot=(ds, 0, 0), origin=[0, top, z2]))
    if dw:
        els.append(box(name + "FlapW", (x1 - lw, top, z1 + 0.3), (x1, top + fl, z2 - 0.3), inside, sides=side, down=side, rot=(0, 0, dw), origin=[x1, top, 0]))
    if de:
        els.append(box(name + "FlapE", (x2, top, z1 + 0.3), (x2 + lw, top + fl, z2 - 0.3), inside, sides=side, down=side, rot=(0, 0, de), origin=[x2, top, 0]))
    return els


def lay_flat(e, name, x, y, z, ry=0):
    """An upright thing (a book, a bottle) laid on its side: turned -90 about z at its bottom east corner, then moved so
    its corner sits at (x, y, z) and turned `ry` about the vertical there. Its own turn, if any, is dropped."""
    e = copy.deepcopy(e)
    for k in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
        e.pop(k, None)
    (x1, y1, z1), (x2, y2, z2) = e["from"], e["to"]
    shift(e, x - x2, y - y1, z - z1)
    g = group(name, [e], (x, y, z), rz=-90)
    if ry:
        g = group(name + "Turn", [g], (x, y, z), ry=ry)
    return g


def keep_only_used(shape):
    used = set()

    def walk(els):
        for e in els:
            for f in e.get("faces", {}).values():
                used.add(f["texture"][1:])
            walk(e.get("children", []))
    walk(shape["elements"])
    missing = used - set(shape["textures"])
    assert not missing, missing
    shape["textures"] = {k: v for k, v in shape["textures"].items() if k in used}
    return shape


def shape_of(base, els, extra_tex=None):
    tex = dict(base.get("textures", {}))
    tex.update(extra_tex or {})
    d = {}
    for k in ("textureWidth", "textureHeight"):
        d[k] = base.get(k, 16)
    d["textures"] = tex
    for k, v in base.items():  # anything else the original carries (textureSizes)
        if k not in ("textureWidth", "textureHeight", "textures", "elements", "editor"):
            d[k] = copy.deepcopy(v)
    d["elements"] = els
    return keep_only_used(d)


# ---------------------------------------------------------------- textures


def tex_img(rel):
    return Image.open(gs.tex_path(rel)).convert("RGB")


def darker(rel, k, seed, dust=30, flecks=()):
    """An inside: a known texture darkened, with a grain of dust (and a few flecks of a colour)."""
    img = ImageEnhance.Brightness(tex_img(rel)).enhance(k)
    rng = random.Random(seed)
    px = img.load()
    for _ in range(dust):
        x, y = rng.randrange(img.width), rng.randrange(img.height)
        px[x, y] = tuple(min(255, v + 9) for v in px[x, y])
    for col in flecks:
        x, y = rng.randrange(img.width), rng.randrange(img.height)
        px[x, y] = col
    return img.convert("RGBA")


def minibar_inside():
    """The minibar's liner: grey-white moulded plastic, a little yellowed, with two ribs where the shelf sat."""
    S = 32
    rng = random.Random(18801)
    img = Image.new("RGB", (S, S))
    px = img.load()
    for y in range(S):
        for x in range(S):
            v = 196 + rng.randint(-6, 6)
            px[x, y] = (v, v - 2, v - 12)
    for y in (10, 11, 21, 22):
        for x in range(S):
            v = 170 + rng.randint(-4, 4)
            px[x, y] = (v, v - 2, v - 10)
    for _ in range(14):  # dried rings and spots
        x, y = rng.randrange(S), rng.randrange(S)
        px[x, y] = (150, 140, 112)
    return img.convert("RGBA")


def shelf47_bare():
    """The Order's shelf face (block/47/shelf) gone through: the books, jars and skulls taken from both shelves, one skull
    and one book left lying on its side."""
    src = tex_img("block/47/shelf")
    img = src.copy()
    px, sp = img.load(), src.load()
    W, H = img.size
    from collections import Counter
    bg = Counter(sp[x, y] for y in range(H) for x in range(1, W - 1)).most_common(1)[0][0]
    rows = [y for y in range(H) if sum(1 for x in range(1, W - 1) if sp[x, y] == bg) >= 4]
    rng = random.Random(4701)
    for y in rows:
        for x in range(1, W - 1):
            if sp[x, y] != bg:
                k = rng.uniform(0.92, 1.08)
                px[x, y] = tuple(min(255, int(v * k)) for v in bg)
    # one skull left, at the end of the upper shelf
    for y in range(2, 15):
        for x in range(W - 6, W - 1):
            if y in rows:
                px[x, y] = sp[x, y]
    # one book on its side on the lower shelf: a spine colour from the books, three rows high above the board
    low = [y for y in rows if y > H // 2]
    floor = max(low) if low else H - 3
    spine = sp[3, 6]
    for y in range(floor - 2, floor + 1):
        for x in range(4, 13):
            px[x, y] = spine if y != floor - 1 else tuple(min(255, int(v * 1.25)) for v in spine)
    for y in range(floor - 2, floor + 1):  # its page edge
        px[13, y] = (214, 204, 170)
    return img.convert("RGBA")


TEXTURES = {
    "block/14/p-crate-inside": lambda: darker("block/14/p-crate", 0.62, 1401, dust=40),
    "block/188/minibar-inside": minibar_inside,
    "block/run/cabinet-inside": lambda: darker("block/run/cabinet", 0.74, 9101, dust=24, flecks=[(150, 140, 120)] * 6),
    "block/run/runbox-inside": lambda: darker("block/run/runbox", 0.7, 9102, dust=20),
    "block/47/shelfbare": shelf47_bare,
}


# ---------------------------------------------------------------- Level 14


def l14_cabinet(base, rust=False):
    """Level 14's glass-fronted medicine cabinet (and the knife cabinet, its rusted twin), lower half: both glass doors
    swung open, the lower drawer pulled out, the shelf bare but for a pill bottle on its side. The upper half keeps its
    own doors shut above it."""
    W = "p-rustcab" if rust else "p-white"
    els = drop(els_of(base), "Item", "Knives0H", "Knives0B", "Knives1H", "Knives1B")
    els.append(box("Deck", (1.75, 6.0, 3.05), (14.25, 6.75, 14.25), W))
    els = pull(els, "Drawer0", ["Pull0"], -4.5, W, W)
    els += [plate("Gap0", (1.25, 2.5, 2.99), (14.75, 4.15, 3.0), "p-black", "north")]
    els = swing(els, ["StileW", "Glass0", "HandleA"], "DoorW", (1, 0, 2.75), ry=96)
    els = swing(els, ["StileE", "Glass1", "HandleB", "StileMid", "Lock"], "DoorE", (15, 0, 2.75), ry=-104)
    if rust:  # one knife left hanging crooked on the upper strip
        k = [box("KnifeLeftH", (12.95, 15, 12.9), (13.55, 16.1, 13.25), "p-black"),
             box("KnifeLeftB", (13.05, 13.5, 12.95), (13.45, 15, 13.15), "p-blade")]
        els.append(group("KnifeLeft", k, (13.25, 15.3, 13.1), rz=28))
        tex = {}
    else:
        pill = box("PillTipped", (4.5, 6.75, 7.0), (6.5, 8.25, 8.5), "p-pillbottle", sides={"east": "p-white", "west": "p-white"})
        els.append(group("PillLying", [pill], (5.5, 6.75, 7.75), ry=-28))
        els.append(box("PillCap", (8.2, 6.75, 6.2), (9.9, 7.25, 7.9), "p-white"))
        tex = {}
    return shape_of(base, els, tex)


def l14_crate(base):
    """The T.14.R.G. crate prised open: the lid stood up on its back edge, the inside bare but for a little straw."""
    els = drop_names(els_of(base), "Box")
    tex = {"inside": "backrooms:block/14/p-crate-inside"}
    els = hollow("Box", 1.5, 0, 2, 14.5, 12.5, 14, "p-crate", "inside", t=0.6) + els
    els = swing(els, ["Lid"], "LidOpen", (8, 12.5, 14.5), rx=104)
    els += [box("Straw0", (3, 0.6, 5), (7.5, 0.9, 8.5), "p-canvas", faces=["up", "north", "west", "east", "south"], rot=(0, 18, 0)),
            box("Straw1", (8.5, 0.6, 9), (12, 0.8, 12.5), "p-canvas", faces=["up", "north", "west", "east", "south"], rot=(0, -31, 0))]
    return shape_of(base, els, tex)


def l14_desk_supplies(base):
    """The reception desk's supplies section: the bandages and pill bottles gone, one empty bottle on its side and a
    crushed pill box on the worktop, the staff side's drawers pulled out."""
    els = drop(els_of(base), "Roll", "Pill0", "Pill1", "Pill2", "PillCap", "Gauze")
    els = drop_names(els, "Box")
    els.append(box("BoxCrushed", (11.6, 12, 4.2), (14.8, 12.6, 6.8), "p-pillbox", up="p-white", rot=(0, 17, 0)))
    els.append(box("CapLoose", (8.0, 12, 5.0), (9.7, 12.6, 6.7), "p-white"))
    els = pull(els, "Drawer2", ["Pull2"], 4.0, "p-veneer-side", "p-veneer-side")
    els = pull(els, "Drawer0", ["Pull0"], 2.2, "p-veneer-side", "p-veneer-side")
    els += [plate("Gap2", (10.75, 7.75, 11.5), (15.25, 10.5, 11.51), "p-black", "south"),
            plate("Gap0", (10.75, 0.75, 11.5), (15.25, 4.0, 11.51), "p-black", "south")]
    return shape_of(base, els)


def l14_locker(base):
    """Level 14's staff lockers, lower half: both doors hanging wide, both compartments bare, the cut padlock on the floor
    and one wire hanger left. The upper half's doors stay shut above it (each half has its own pair)."""
    els = [e for e in els_of(base) if e["name"] in ("Plinth", "Divider", "Door0", "Louvre04", "Louvre05", "Louvre06", "Latch0",
                                                  "Door1", "Louvre14", "Louvre15", "Louvre16", "Latch1")]
    for e in els:  # (the ajar shape's right door is already turned: start it from shut)
        for k in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
            e.pop(k, None)
    S, K = "p-lockersteel", "p-black"
    for e in els:
        if e["name"] in ("Door0", "Door1"):
            gs.back_face(e, S)
    els += [
        box("BackW", (0, 1.4, 15.2), (8, 16, 16), S, sides={"north": K}),
        box("SideW", (0, 1.4, 3), (0.6, 16, 15.2), S, sides={"east": K}),
        box("FloorW", (0.6, 1.4, 3), (7.6, 1.9, 15.2), S, up="p-darksteel"),
        box("Middle", (7.6, 1.4, 3), (8.4, 16, 15.2), S, sides={"west": K, "east": K}),
        box("BackE", (8, 1.4, 15.2), (16, 16, 16), S, sides={"north": K}),
        box("SideE", (15.4, 1.4, 3), (16, 16, 15.2), S, sides={"west": K}),
        box("FloorE", (8.4, 1.4, 3), (15.4, 1.9, 15.2), S, up="p-darksteel"),
    ]
    els = swing(els, ["Door0", "Louvre04", "Louvre05", "Louvre06", "Latch0"], "DoorW", (0.35, 0, 2.8), ry=112)
    els = swing(els, ["Door1", "Louvre14", "Louvre15", "Louvre16", "Latch1"], "DoorE", (15.65, 0, 2.8), ry=-100)
    lock = [box("Padlock", (2.4, 1.9, 6.2), (3.2, 2.7, 7.4), "p-brass"),
            box("Shackle", (2.55, 2.7, 6.5), (3.05, 3.1, 7.1), "p-chrome")]
    els.append(group("PadlockFallen", lock, (2.8, 1.9, 6.8), rz=90))
    hanger = [box("HangerBar", (9.4, 14.2, 12.6), (14.6, 14.5, 12.9), "p-chrome"),
              box("HangerHook", (11.85, 14.5, 12.6), (12.15, 15.6, 12.9), "p-chrome")]
    els.append(group("Hanger", hanger, (12, 15.6, 12.75), rz=-18))
    return shape_of(base, els, {"p-brass": "backrooms:block/14/p-brass", "p-chrome": "backrooms:block/14/p-chrome",
                                "p-black": "backrooms:block/14/p-black"})


def l14_waitchair_soda(base):
    """The waiting room seat after the soft drink went: the bottles taken, a sticky ring on the cushion and the cap."""
    els = drop(els_of(base), "Soda", "Tipped")
    els.append(plate("Ring", (3.6, 8.26, 5.8), (6.4, 8.27, 8.2), "p-bottlebrown", "up"))
    els.append(box("CapLoose", (9.6, 8.25, 5.2), (10.7, 8.85, 6.3), "p-cap", rot=(0, 25, 0)))
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 15


def l15_locker(base):
    """Level 15's steel locker, lower half: both doors swung open, both compartments bare, the lab coat taken and its
    hanger dropped on the floor, one more hanger left on the rail. Each half has its own doors, so the upper half stays
    shut above it."""
    src = {e["name"]: e for e in els_of(base)}
    G, D = "steelgrey", "dark"
    els = [src["Plinth"], src["Stile"]]
    els += [
        box("BackW", (0.5, 0, 14.5), (8.25, 16, 15.5), G),
        box("SideW", (0.5, 0, 2), (1, 16, 14.5), G),
        box("FloorW", (1, 0, 2), (7.75, 1, 14.5), G),
        box("InsideW", (1, 0, 14.4), (7.75, 16, 14.5), D, faces=["north"]),
        box("Middle", (7.75, 0, 2), (8.25, 16, 14.5), G, sides={"west": D, "east": D}),
        box("BackE", (8.25, 0, 14.5), (15.5, 16, 15.5), G),
        box("SideE", (15, 0, 2), (15.5, 16, 14.5), G),
        box("FloorE", (8.25, 0, 2), (15, 1, 14.5), G),
        box("InsideE", (8.25, 0, 14.4), (15, 16, 14.5), D, faces=["north"]),
    ]
    for e in ("SideW", "SideE"):
        by_name(els, e)["faces"]["east" if e == "SideW" else "west"]["texture"] = "#" + D
    doors = {k: copy.deepcopy(v) for k, v in src.items() if k[:-1] in ("Door", "Handle", "Vents")}
    for e in doors.values():
        for k in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
            e.pop(k, None)
    els += list(doors.values())
    els = swing(els, ["Door0", "Handle0", "Vents0"], "DoorW", (0.75, 8, 1.75), ry=108)
    els = swing(els, ["Door1", "Handle1", "Vents1"], "DoorE", (15.25, 8, 1.75), ry=-96)
    els.append(box("HangerFallen", (2.2, 1.0, 6.0), (7.2, 1.4, 6.5), "brushed", rot=(0, 24, 0)))
    els.append(box("Hanger", (9.5, 15.25, 10.5), (14.5, 15.75, 11), "brushed", rot=(0, 0, -9)))
    return shape_of(base, els, {"brushed": "backrooms:block/15/brushed"})


# ---------------------------------------------------------------- Level 36


def l36_duffel(base):
    """A duffel bag unzipped and slumped, its mouth gaping dark."""
    els = drop_names(els_of(base), "Body", "Round", "Zip", "EndW", "EndE", "StrapA", "StrapB", "Handle")
    C, S = "r4-canvas", "strap"
    els += [
        box("Body", (1.5, 0, 4.5), (14.5, 3.4, 11.5), C),
        box("Round", (1.5, 0.6, 3.6), (14.5, 2.8, 12.4), C),
        box("EndW", (1, 0.6, 5), (1.5, 3.2, 11), S),
        box("EndE", (14.5, 0.6, 5), (15, 3.2, 11), S),
        plate("Mouth", (2.4, 3.41, 5.9), (13.6, 3.42, 10.1), "black", "up"),
        box("LipN", (2.2, 3.4, 4.6), (13.8, 3.75, 5.9), C, rot=(-22, 0, 0), origin=[8, 3.4, 5.9]),
        box("LipS", (2.2, 3.4, 10.1), (13.8, 3.75, 11.4), C, rot=(26, 0, 0), origin=[8, 3.4, 10.1]),
        box("ZipN", (2.4, 3.4, 5.7), (13.6, 3.6, 5.95), "black"),
        box("ZipS", (2.4, 3.4, 10.05), (13.6, 3.6, 10.3), "black"),
        box("StrapA", (5, 3.4, 10.3), (5.75, 3.7, 14.3), S),
        box("StrapB", (10.25, 3.4, 10.4), (11, 3.7, 14.1), S, rot=(0, 12, 0)),
        box("Handle", (5, 0, 12.8), (11, 0.5, 13.8), S, rot=(0, -6, 0)),
    ]
    return shape_of(base, els)


def l36_garment(base):
    """The garment bag lying unzipped, its fold thrown back and the lining showing: nothing on the hanger."""
    src = {e["name"]: e for e in els_of(base)}
    inner = []
    for k in ("Bag", "Hook"):
        e = src[k]
        for q in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
            e.pop(q, None)
        inner.append(e)
    inner.append(plate("Lining", (2.3, 2.26, 2.8), (13.7, 2.27, 13.2), "pack-dark", "up"))
    fold = src["Fold"]
    for q in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
        fold.pop(q, None)
    fold["faces"]["down"] = {"texture": "#pack-dark", "uv": [0, 0, 13, 5]}
    tag = src["Tag"]
    for q in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
        tag.pop(q, None)
    # the fold thrown back on its hinge (its far edge, z 7), leaning past upright, its lining to the front
    inner.append(group("FoldOpen", [fold, tag], (8, 2.25, 7), rx=110))
    inner.append(box("HangerHook", (7.5, 2.27, 11.5), (8.5, 2.6, 14), "chrome"))
    return shape_of(base, [group("Lie", inner, (8, 0, 8), ry=14)], {"pack-dark": "backrooms:block/36/props/pack-dark"})


def l36_spinner(base):
    """A hard-shell case lying open on its back hinge, the lid stood up, the lining bare but for its loose straps."""
    els = els_of(base)
    for e in els:
        for q in ("rotationX", "rotationY", "rotationZ", "rotationOrigin"):
            e.pop(q, None)
    lid, rest = take(els, ["ShellB", "Grip"])
    shell_a = by_name(rest, "ShellA")
    shell_a["faces"]["up"] = {"texture": "#pack-dark", "uv": [0, 0, 12, 13]}
    by_name(lid, "ShellB")["faces"]["down"] = {"texture": "#pack-dark", "uv": [0, 0, 12, 13]}
    rest = [e for e in rest if e["name"] != "Seam"]
    rest.append(box("SeamBase", (1.85, 3.3, 1.35), (14.15, 3.55, 14.65), "darkplastic", faces=["north", "south", "east", "west"]))
    rest += [box("StrapL", (4.5, 3.5, 3), (5.3, 3.7, 13), "strap", rot=(0, 7, 0)),
             box("StrapR", (10.7, 3.5, 4), (11.5, 3.7, 12.5), "strap", rot=(0, -11, 0))]
    opened = group("Lid", lid, (8, 3.75, 14.5), rx=104)
    return shape_of(base, [group("Lie", rest + [opened], (8, 0, 8), ry=-9)],
                    {"pack-dark": "backrooms:block/36/props/pack-dark", "strap": "backrooms:block/36/props/strap"})


def l36_upright(base):
    """The upright trolley case with its front half swung open on its side like a door, the lining bare."""
    els = els_of(base)
    shell = by_name(els, "Shell")
    front = copy.deepcopy(shell)
    front["name"] = "ShellFront"
    front["to"][2] = 7.9
    front["faces"]["south"] = {"texture": "#pack-dark", "uv": [0, 0, 10, 14.25]}
    back = shell
    back["name"] = "ShellBack"
    back["from"][2] = 8.1
    back["faces"]["north"] = {"texture": "#pack-dark", "uv": [0, 0, 10, 14.25]}
    els = drop_names(els, "Seam")
    els.append(front)
    els.append(box("SeamBack", (2.85, 0.75, 7.9), (13.15, 15, 8.1), "darkplastic", sides={"north": "pack-dark"}))
    els = swing(els, ["ShellFront", "Tag"], "FrontOpen", (13, 0, 7.9), ry=-118)
    return shape_of(base, els, {"pack-dark": "backrooms:block/36/props/pack-dark"})


# ---------------------------------------------------------------- Level 188


def l188_cart(base):
    """The housekeeping cart picked over: the clean towels down to one untidy pile, the spray bottles gone, the linen
    bag hanging empty."""
    els = drop_names(els_of(base), "Towels", "Towels2", "Bottle1", "Bottle2", "Bag")
    els += [box("TowelPile", (3, 14.8, 5.5), (9, 15.9, 10.5), "towel", rot=(0, 14, 0)),
            box("TowelFold", (4, 15.9, 6.5), (7.5, 16.4, 9.2), "towel", rot=(0, -9, 0)),
            box("BagEmpty", (15, 6.2, 5.4), (16.2, 13, 10.6), "linenbag", rot=(0, 0, 4), origin=[15, 13, 8])]
    return shape_of(base, els)


def l188_minibar(base):
    """The minibar with its door hanging open and its shelf bare."""
    els = drop_names(els_of(base), "Body")
    I, F = "inside", "fridge"
    els = hollow("Body", 3, 0, 5, 13, 9, 15, F, I, t=0.6, top=True) + els
    els.append(box("Shelf", (3.6, 4.4, 5.6), (12.4, 4.6, 14.4), "chrome", faces=["up", "down", "north"]))
    door, els = take(els, ["Door", "Handle"])
    d = by_name(door, "Door")
    d["faces"]["south"] = {"texture": "#" + I, "uv": [0, 0, 9.6, 8.2]}
    door.append(box("DoorBin", (4, 2.2, 5.0), (12, 2.6, 6.0), "chrome", faces=["up", "north", "south", "east", "west"]))
    els.append(group("DoorOpen", door, (3.2, 0, 4.85), ry=112))
    return shape_of(base, els, {I: "backrooms:block/188/minibar-inside"})


def l188_nightstand(base):
    """The bedside table with its drawer pulled out and empty (the lamp stays, lit or not as the room has it)."""
    els = pull(els_of(base), "Drawer", ["Knob"], -4.2, "oak", "oak")
    els.append(plate("Gap", (3.6, 5, 4.99), (12.4, 8.2, 5.0), "black", "north"))
    return shape_of(base, els, {"black": "backrooms:block/188/black"})


def l188_wardrobe_lower(base):
    """The wardrobe's lower half gone through: the robes' skirts pulled down off their hangers, one left slumped on the
    floor. (The upper half, not searched with it, keeps its rail and the robes' shoulders.)"""
    els = drop_names(els_of(base), "Robe0", "Robe1")
    els += [box("RobeHeap", (3, 1.6, 9.2), (10.5, 2.8, 14.6), "robe", rot=(0, 9, 0)),
            box("RobeFold", (4.2, 2.8, 10), (8.6, 3.8, 13.4), "robe", rot=(0, -14, 0)),
            box("RobeSleeve", (9.5, 1.6, 9.4), (12.5, 2.3, 10.6), "robe", rot=(0, 31, 0)),
            box("HangerDown", (11.2, 1.6, 8.6), (11.8, 2.2, 14.2), "chrome", rot=(0, 38, 0))]
    return shape_of(base, els, {"chrome": "backrooms:block/188/chrome"})


def l188_wardrobe_upper(base):
    """The wardrobe's upper half once the lower is gone through (it has nothing of its own to find, and follows the
    lower when that is searched, src/Salvage/SearchSystem.cs): the robes gone off the rail, one hanger knocked askew,
    one gone (it lies on the floor below), the iron knocked on its side. The safe stays shut."""
    els = drop_names(els_of(base), "Robe0", "Robe1", "Shoulder0", "Shoulder1", "Hanger1")
    els = swing(els, ["Hanger0"], "HangerAskew", (4.6, 6.4, 11.8), rx=24)
    els = swing(els, ["Iron"], "IronOver", (5, 10.4, 12.5), rz=90)
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 3999


def l3999_lostfound(base):
    """The Lost and Found bin with its lid thrown back and nothing inside."""
    els = drop_names(els_of(base), "Shirt", "Sleeve")
    els = swing(els, ["Lid", "Flap"], "LidOpen", (8, 13, 13.4), rx=108)
    return shape_of(base, els)


def l3999_prizecase(base):
    """The abandoned prize case smashed open: the front glass broken out to jagged stubs, the prizes all taken, glass
    on the counter."""
    els = drop(els_of(base), "Prize")
    els = drop_names(els, "GlassF")
    G = "glass-cracked"
    els += [
        box("StubL", (0.8, 9.2, 0.8), (3.4, 11.8, 1), G, faces=["north", "south", "up"]),
        box("StubB", (3.4, 9.2, 0.8), (8.8, 10.1, 1), G, faces=["north", "south", "up"]),
        box("StubR", (11.2, 9.2, 0.8), (15.2, 10.6, 1), G, faces=["north", "south", "up"]),
        box("StubTop", (9.5, 12.9, 0.8), (15.2, 13.8, 1), G, faces=["north", "south", "down"]),
        box("Shard2", (9.5, 9.1, 3.5), (11.8, 9.25, 5.4), G, faces=["up"], rot=(0, -37, 0)),
        box("Shard3", (5.5, 9.1, 10.5), (7, 9.25, 12.5), G, faces=["up"], rot=(0, 52, 0)),
    ]
    return shape_of(base, els)


def l3999_trashbin(base):
    """The arcade's trash bin with its lid up and nothing left in it."""
    els = els_of(base)
    for e in els:
        if e["name"].startswith("Can") and "up" in e["faces"]:
            e["faces"]["up"]["texture"] = "#black"
    els = swing(els, ["Lid", "Lidb", "Lidc", "Lidd", "Knob", "Mouth"], "LidOpen", (8, 12, 12.8), rx=100)
    return shape_of(base, els, {"black": "backrooms:block/3999/black"})


def l3999_ticketpile(base):
    """The tray of tickets scooped out: a few strips and one small drift left."""
    els = drop(els_of(base), "Heap")
    els.append(box("Drift", (9.5, 1, 9.2), (12.5, 1.7, 11.6), "tickets", rot=(0, 16, 0)))
    els.append(box("Strip3", (4, 1, 5), (8, 1.3, 6.2), "tickets", rot=(0, -12, 0)))
    return shape_of(base, els)


def l3999_cabinet_dead(base):
    """The dead arcade cabinet with its coin door prised open and the cash box out on the floor, empty."""
    els = drop_names(els_of(base), "Lock")
    els = swing(els, ["CoinDoor", "CoinEntry0", "CoinSlot0", "CoinButton0", "CoinEntry1", "CoinSlot1", "CoinButton1"],
                "CoinDoorOpen", (5, 0, 2.85), ry=118)
    els.append(plate("CoinHole", (5, 3.5, 2.99), (11, 9.5, 3.0), "black", "north"))
    cash = hollow("CashBox", 6.0, 0, -1.8, 10.0, 1.8, 1.6, "darksteel", "black", t=0.3, front=True)
    els.append(group("CashBoxOut", cash, (8, 0, 0), ry=23))
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 52


def l52_desk(base):
    """The school desk with its lid lifted on its hinge and the book box under it empty."""
    els = swing(els_of(base), ["Top"], "LidUp", (8, 12.2, 2.2), rx=-58)
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 974


def l974_closetrod(base):
    """The closet rod with the dresses and shirts taken: bare hangers, one knocked crooked, one gone from its hook."""
    els = drop(els_of(base), "Bodice", "Skirt", "Shoulders", "Shirt")
    els = drop_names(els, "Hanger0")
    els = swing(els, ["Hanger1"], "Hanger1Askew", (5, 11, 10), rx=24)
    els = swing(els, ["Hanger3"], "Hanger3Askew", (11, 11, 10), rx=-15, rz=0)
    return shape_of(base, els)


def l974_nightstand(base):
    """The bedside table with its drawer pulled out empty, the vitamin jars gone and the bottle knocked over."""
    els = drop_names(els_of(base), "Jar1", "Lid1", "Jar2", "Lid2", "Bottle", "Cap")
    els = pull(els, "DrawerZ", ["DrawerField", "DrawerX", "DrawerY", "Knob"], -4.4, "trim", "trim")
    els.append(plate("Gap", (3.15, 6.15, 1.99), (12.85, 9.05, 2.0), "ink", "north"))
    bottle = by_name(base["elements"], "Bottle")
    els.append(lay_flat(bottle, "BottleOver", 9.0, 10.8, 2.6, ry=-20))
    cap = by_name(base["elements"], "Cap")
    c = shift(copy.deepcopy(cap), -0.2, -4.2, 5.6)
    c["name"] = "CapLoose"
    els.append(c)
    return shape_of(base, els, {"ink": "backrooms:block/974/ink"})


def plush_groups(els, starts):
    """The heap's plushies: runs of elements, each starting at one of the indices in `starts`."""
    bounds = list(starts) + [len(els)]
    return [els[bounds[i]:bounds[i + 1]] for i in range(len(starts))]


def l974_plushheap(base, keep, lie, starts):
    """The heap of plushies carried off: one left, fallen over, and some stuffing."""
    groups = plush_groups(els_of(base), starts)
    kept = groups[keep]
    origin, rot = lie
    els = [group("Fallen", kept, origin, **rot)]
    els += [box("Fluff0", (3.6, 0, 9.2), (6.2, 0.7, 10.8), "fur-white", rot=(0, 30, 0)),
            box("Fluff0b", (4.4, 0.7, 9.6), (5.6, 1.1, 10.5), "fur-white", rot=(0, 12, 0)),
            box("Fluff1", (10.5, 0, 9.5), (12.4, 0.5, 10.6), "fur-white", rot=(0, -20, 0)),
            box("Fluff2", (8.6, 0, 12.4), (10.0, 0.6, 13.4), "fur-white", rot=(0, 55, 0))]
    return shape_of(base, els, {"fur-white": "backrooms:block/974/fur-white"})


# ---------------------------------------------------------------- Level ! (run-)


def run_bedside(base):
    """The ward's bedside cabinet with its drawer pulled out, its door open on an empty shelf, the cup knocked over."""
    els = drop_names(els_of(base), "Cup", "Body")
    B, I = "bedside", "inside"
    # the carcass opened up below the drawer: a bare cupboard with one shelf where the door was
    els = [box("Body", (2, 9.5, 2), (14, 14, 14), B, down=I),
           box("Bottom", (2, 0.5, 2), (14, 1.5, 14), B, up=I),
           box("SideW", (2, 1.5, 2), (2.5, 9.5, 14), B, sides={"east": I}),
           box("SideE", (13.5, 1.5, 2), (14, 9.5, 14), B, sides={"west": I}),
           box("Back", (2.5, 1.5, 13.4), (13.5, 9.5, 14), B, sides={"north": I}),
           box("Shelf", (2.5, 5.2, 2.6), (13.5, 5.6, 13.4), I)] + els
    els = pull(els, "Drawer", ["DrawerSides", "Handle"], -4.0, I, B)
    els += [plate("GapDrawer", (2.5, 10, 1.99), (13.5, 13.5, 2.0), "rubber", "north")]
    for e in els:
        if e["name"] == "Door":
            gs.back_face(e, B)
    els = swing(els, ["Door", "DoorSides", "Knob"], "DoorOpen", (2.5, 0, 1.7), ry=104)
    cup = by_name(base["elements"], "Cup")
    els.append(lay_flat(cup, "CupOver", 12.5, 15, 8.6, ry=30))
    return shape_of(base, els, {"rubber": "backrooms:block/run/rubber", "inside": "backrooms:block/run/cabinet-inside"})


def run_boxes(base):
    """The pile of boxes gone through: the big one open and empty, the one on top torn flat, the other open."""
    els = drop_names(els_of(base), "Big", "BigTop", "FlapA", "FlapB", "Top", "TopTop", "Second", "SecondTop")
    S, I = "runbox", "inside"
    els += open_carton("Big", 1.5, 2, 9.5, 9, 7, S, I, flaps=(58, 0, 0, -40))
    second = open_carton("Second", 9, 9, 14.6, 14.6, 5.5, S, I, flaps=(30, 44, 0, 0))
    els.append(group("SecondTurn", second, (11.8, 0, 11.8), ry=24))
    els.append(box("FlatTop", (2.5, 0, 9.5), (8.2, 0.6, 14.6), S, up="runboxtop", rot=(0, -21, 0)))
    return shape_of(base, els, {I: "backrooms:block/run/runbox-inside"})


def run_crashcart(base):
    """The crash cart with its drawers pulled out at odd lengths, all empty."""
    els = els_of(base)
    for d, dz in ((1, -3.2), (3, -5.0), (4, -1.8)):
        els = pull(els, "Drawer%d" % d, ["Label%d" % d, "Pull%d" % d], dz, "cartside", "cartside", depth=7)
        f = [e for e in base["elements"] if e["name"] == "Drawer%d" % d][0]
        els.append(plate("Gap%d" % d, (f["from"][0], f["from"][1], 2.99), (f["to"][0], f["to"][1], 3.0), "rubber", "north"))
    return shape_of(base, els)


def run_medcabinet(base):
    """The wall medicine cabinet with its mirror door swung open on bare shelves."""
    els = drop_names(els_of(base), "Box")
    I, C = "inside", "cabinet"
    els += [
        box("BoxBottom", (2, 0, -4), (14, 0.5, 0), C, up=I),
        box("BoxTop", (2, 11.5, -4), (14, 12, 0), C, down=I),
        box("BoxSideW", (2, 0.5, -4), (2.5, 11.5, 0), C, sides={"east": I}),
        box("BoxSideE", (13.5, 0.5, -4), (14, 11.5, 0), C, sides={"west": I}),
        plate("BoxBack", (2.5, 0.5, -0.01), (13.5, 11.5, 0), I, "north"),
        box("Shelf", (2.5, 5.8, -3.6), (13.5, 6.2, -0.01), I),
    ]
    for e in els:
        if e["name"] == "Front":
            gs.back_face(e, C)
    els = swing(els, ["Front", "FrontSides", "Mirror", "MirrorFrameT", "MirrorFrameB", "MirrorFrameL", "MirrorFrameR", "Catch"],
                "DoorOpen", (2.2, 0, -4.2), ry=108)
    return shape_of(base, els, {I: "backrooms:block/run/cabinet-inside"})


def run_safeshelf(base):
    """The safe room's wire shelf cleared: the Almond Water and the bars gone, one cap and a torn wrapper left."""
    els = drop(els_of(base), "Bottle", "Bar", "Cap")
    els += [box("CapLoose", (6.2, 7.4, 13.2), (7.0, 8.0, 14.0), "bottlecap", rot=(0, 0, 90), origin=[6.6, 7.7, 13.6]),
            box("Wrapper", (9.8, 1.9, 12.4), (12.6, 2.05, 13.6), "foil", rot=(0, 22, 0)),
            box("WrapperBit", (3.5, 13.0, 12.6), (5.0, 13.12, 13.3), "foil", rot=(0, -40, 0))]
    return shape_of(base, els)


def run_shelf(base, kind):
    """Level !'s steel shelving gone through: the boxes opened and emptied, one torn flat. (The box that stands across
    the lower and upper halves is left, so neither half ends in mid-air.)"""
    S, I = "runbox", "inside"
    els = els_of(base)
    if kind == "standing-lower":
        els = drop_names(els, "BoxA", "BoxB", "BoxD")
        els += open_carton("BoxA", 2, 10.5, 7, 15.5, 4.5, S, I, y0=2, flaps=(40, 0, 0, -30))
        els.append(box("FlatB", (8, 2, 11), (13.6, 2.4, 15.4), S, rot=(0, 9, 0)))
        els.append(box("FlatD", (9.2, 12, 10.8), (13.8, 12.35, 15.2), S, rot=(0, -14, 0)))
    elif kind == "standing-upper":
        els = drop_names(els, "BoxE")
        els += open_carton("BoxE", 2.5, 11, 6.5, 15, 3, S, I, y0=6, flaps=(36, 0, 0, 0))
        els.append(box("FlatF", (8, 15.5, 11), (13, 15.85, 15.2), S, rot=(0, 12, 0)))
    elif kind == "fallen-a":
        els = drop_names(els, "SpillA", "SpillB")
        a = open_carton("SpillA", 0.5, 11.5, 4.5, 15.5, 3, S, I, flaps=(30, 30, 0, 0))
        els.append(group("SpillATurn", a, (2.5, 1.5, 13.5), ry=20))
        els.append(box("FlatB", (11.6, 0, 2.6), (16, 0.4, 7.4), S, rot=(0, -15, 0)))
    else:
        els = drop_names(els, "SpillC", "SpillD")
        c = open_carton("SpillC", 0.8, 9, 4.8, 13, 3, S, I, flaps=(0, 34, 40, 0))
        els.append(group("SpillCTurn", c, (2.8, 1.5, 11), ry=35))
        els.append(box("FlatD", (11.2, 0, 1.6), (15.8, 0.4, 6.4), S, rot=(0, 8, 0)))
    return shape_of(base, els, {I: "backrooms:block/run/runbox-inside"})


def run_tray(base, kind):
    """The supply tray taken from: nothing on the dish but a torn wrapper, or the bottle's cap."""
    els = drop_names(els_of(base), *(["Bar"] if kind == "bar" else ["Bottle", "Neck", "Cap"]))
    if kind == "bar":
        els += [box("Crumple", (6.6, 9, 7.3), (7.8, 9.9, 8.5), "foil", rot=(0, 28, 0)),
                box("CrumpleBit", (7.4, 9.5, 7.6), (8.2, 10.2, 8.3), "foil", rot=(0, -17, 0)),
                box("Tear", (8.8, 9, 7.9), (10.2, 9.08, 8.5), "foil", rot=(0, -35, 0))]
    else:
        els.append(box("CapLoose", (8.6, 9, 7.2), (9.3, 10, 8.2), "bottlecap", rot=(0, 0, 90), origin=[8.95, 9.35, 7.7]))
    return shape_of(base, els)


# ---------------------------------------------------------------- The End


def free_x(length, lo, hi, taken, prefer):
    """The x nearest `prefer` where [x, x + length] fits in lo..hi clear of the `taken` (x1, x2) spans."""
    best = None
    x = lo
    while x + length <= hi + 1e-6:
        if all(x + length <= a or x >= b for a, b in taken):
            if best is None or abs(x - prefer) < abs(best - prefer):
                best = x
        x = round(x + 0.1, 4)
    return best


def span_x(e, pad=0.2):
    """An element's x span on the shelf, a leaning one's lean allowed for."""
    a, b = e["from"][0], e["to"][0]
    if e.get("rotationZ"):
        h = e["to"][1] - e["from"][1]
        lean = abs(math.sin(math.radians(e["rotationZ"]))) * h
        a, b = a - lean, b + lean
    return (a - pad, b + pad)


def books_gone(els, lo, hi, drop_also=()):
    """A shelf's books taken: the standing ones gone, a leaning one left leaning, and one laid on its side on the lowest
    shelf that had books, in the clear space nearest where it stood (between lo and hi, the shelf's inside)."""
    books = [e for e in els if e["name"].startswith("Book")]
    lean = [b for b in books if b.get("rotationZ")]
    rest = [e for e in els if not e["name"].startswith(("Book",) + tuple(drop_also))]
    upright = [b for b in books if not b.get("rotationZ")]
    y = min(b["from"][1] for b in upright)
    first = [b for b in upright if abs(b["from"][1] - y) < 0.01][0]
    keep = [b for b in lean if abs(b["from"][1] - y) < 0.01][:1] or lean[:1]
    w = first["to"][0] - first["from"][0]
    h = first["to"][1] - first["from"][1]
    taken = [span_x(e) for e in rest + keep
             if e["to"][1] > y + 0.05 and e["from"][1] < y + w + 0.5 and e["to"][2] > first["from"][2] and e["from"][2] < first["to"][2]
             and not e["name"].startswith(("Side", "Back", "Spine", "Shelf", "Lip", "Deck", "Kick", "Cap", "Cornice", "Frieze",
                                           "Moulding", "Crown", "Plinth"))]
    x = free_x(h, lo, hi, taken, first["from"][0])
    if x is None:  # no room to lay it down (a deep shelf with jars on it): it stays standing
        return rest + keep + [first]
    return rest + keep + [lay_flat(first, "BookFlat", x, y, first["from"][2], ry=-6)]


def end_shelves(base):
    """The End's shelving taken from: one book lying on its side, the leaning one still leaning."""
    return shape_of(base, books_gone(els_of(base), 1.7, 14.3))


def end_catalogue(base):
    """The card catalogue gone through: drawers pulled out at odd lengths along the rows, every one empty."""
    els = els_of(base)
    pulled = (("02", -3.0), ("13", -5.0), ("21", -2.2), ("22", -6.0), ("34", -3.6), ("30", -1.4))
    for d, dz in pulled:
        f = by_name(base["elements"], "D" + d)
        els = pull(els, "D" + d, ["Lbl" + d, "Fr" + d, "P" + d], dz, "oak", "oak-light", depth=6.0, inset=0.3)
        els.append(plate("Gap" + d, (f["from"][0], f["from"][1], 2.99), (f["to"][0], f["to"][1], 3.0), "shopdark", "north"))
    return shape_of(base, els, {"shopdark": "backrooms:block/end/shopdark", "oak": "backrooms:block/end/oak"})


def end_stock_pallet(base):
    """The wrapped pallet of stock broken into: the film slit and peeled down, the top layer of boxes and one more gone."""
    els = drop_names(els_of(base), "Wrap", "Label", "Box20", "Box21", "Box22", "Box23", "Box13")
    W = "wrap"
    els += [
        box("FilmN", (0.4, 2, 0.4), (15.6, 6.5, 0.45), W, faces=["north", "south"]),
        box("FilmS", (0.4, 2, 15.55), (15.6, 5.2, 15.6), W, faces=["north", "south"]),
        box("FilmW", (0.4, 2, 0.45), (0.45, 7.4, 15.55), W, faces=["east", "west"]),
        box("FilmE", (15.55, 2, 0.45), (15.6, 4.6, 15.55), W, faces=["east", "west"]),
        box("FilmFlap", (6, 6.5, 0.2), (12.5, 13.5, 0.25), W, faces=["north", "south"], rot=(-24, 0, 0), origin=[9, 6.5, 0.3]),
        box("FilmRag", (1, 13.9, 2), (7, 14.0, 9), W, faces=["up", "down"], rot=(0, 18, 0)),
    ]
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 120


def l120_shelf(base):
    """Level 120's steel shelving, lower half, gone through: most boxes taken, one left open, a binder lying flat and a
    carton torn flat on the upper deck."""
    els = drop_names(els_of(base), "Box03", "Tag03", "Box07", "Tag07", "Box11", "Tag11", "Box16", "Tag16", "Binder01")
    binder = by_name(base["elements"], "Binder01")
    els.append(lay_flat(binder, "BinderFlat", 2.6, 1.9, 4.0, ry=12))
    els.append(box("FlatBox", (2.0, 9.4, 3.5), (8.5, 9.75, 12.5), "box-cardboard", rot=(0, -7, 0)))
    return shape_of(base, els)


# ---------------------------------------------------------------- Level 47


def l47_bookcase(base):
    """The Order's bookcase gone through: the scrolls taken, most of the books with them, one book lying on its side and
    one still leaning; the jars and bottles left."""
    return shape_of(base, books_gone(els_of(base), 1.7, 14.3, drop_also=("Scroll",)))


# ---------------------------------------------------------------- the blocks


def load_table():
    with open(os.path.join(ASSETS, "config", "searchables.json"), encoding="utf-8") as f:
        return json.load(f)


TABLE = load_table()


def materials_for(entry):
    """Item codes (domain:path, wildcards) a searchables.json entry counts as material."""
    e = next(p for p in TABLE["props"] if p["block"] == entry)
    m = e["materials"] if "materials" in e else TABLE["materials"] + e.get("extraMaterials", [])
    return [c if ":" in c else "backrooms:" + c for c in m]


def is_material(code, mats):
    code = code if ":" in code else "backrooms:" + code
    return any(fnmatch.fnmatchcase(code, m) for m in mats)


def codes_of(t):
    groups = t.get("variantgroups") or []
    if not groups:
        return [t["code"]]
    return [t["code"] + "-" + "-".join(c) for c in itertools.product(*[g["states"] for g in groups])]


def rename_pattern(p, old, new):
    if p == old:
        return new
    if p.startswith(old + "-"):
        return new + p[len(old):]
    return p


def fix_shape(v, shapes, code):
    if isinstance(v, dict) and "base" in v:
        b = v["base"]
        key = b.split(":")[-1]
        assert key in shapes, (code, b)
        v["base"] = ("backrooms:" if ":" in b else "") + shapes[key]
    return v


def make_blocktype(job):
    orig = gs.load_json("blocktypes", *job["file"].split("/"))
    old, new = orig["code"], job["code"]
    t = copy.deepcopy(orig)
    t["code"] = new
    for g in t.get("variantgroups") or []:
        if g["code"] in job.get("states", {}):
            keep = job["states"][g["code"]]
            assert set(keep) <= set(g["states"]), (new, keep)
            g["states"] = [s for s in g["states"] if s in keep]
    codes = codes_of(t)
    mats = materials_for(job["entry"])

    def matches(p):
        return any(fnmatch.fnmatchcase(c, p) for c in codes)

    def material_rows(rows):
        return [d for d in rows if is_material(d["code"], mats)]

    out = {}
    for k, v in t.items():
        if k.lower().endswith("bytype") and isinstance(v, dict):
            nv = {}
            for p, val in v.items():
                p2 = rename_pattern(p, old, new)
                if not matches(p2):
                    continue
                if k.lower() == "shapebytype":
                    val = fix_shape(val, job["shapes"], p2)
                elif k.lower() == "dropsbytype":
                    val = material_rows(val)
                elif k.lower() == "texturesbytype" and job.get("textures"):
                    val = job["textures"](val)
                nv[p2] = val
            if nv:  # (one that named only the states left out goes)
                out[k] = nv
        elif k == "shape":
            out[k] = fix_shape(v, job["shapes"], new)
        elif k == "drops":
            out[k] = material_rows(v)
        elif k == "creativeinventory":
            ci = {}
            for tab, pats in v.items():
                pats = [rename_pattern(p, old, new) for p in pats]
                pats = [p for p in pats if matches(p)] or [codes[0]]
                ci[tab] = pats
            out[k] = ci
        else:
            out[k] = v
    for k, v in (job.get("boxes") or {}).items():
        out[k] = v
    rel = ("blocktypes",) + tuple(job["file"].split("/")[:-1]) + (new + ".json",)
    gs.write_json(out, rel, "Generated by %s. %s" % (GEN, job["what"]))
    return codes


# ---------------------------------------------------------------- the jobs

# file: original blocktype under blocktypes/; entry: its searchables.json entry; code: the emptied block's code;
# states: the variant states kept (the ones a search swaps); shapes: original shape (as the blocktype names it, no domain)
# -> (new shape path, builder); name: (en, es) for the lang files; after: the original's name key the new one follows.

def J(file, entry, code, shapes, name, after, what, states=None, **kw):
    d = dict(file=file, entry=entry, code=code, shapes=shapes, name=name, after=after, what=what, states=states or {})
    d.update(kw)
    return d


def S(path, fn, *args, **kw):
    return (path, lambda base: fn(base, *args, **kw))


JOBS = [
    J("14/l14-cabinet.json", "l14-cabinet", "l14-cabinetbare",
      {"block/14/l14-cabinet-lower": S("block/14/l14-cabinetbare-lower", l14_cabinet)},
      ("Emptied Medicine Cabinet", "Botiquín Vaciado"), "block-l14-cabinet-*",
      "The medicine cabinet's lower half with its glass doors open, its drawer out and its shelf bare.", states={"part": ["lower"]}),
    J("14/l14-crate.json", "l14-crate", "l14-cratebare",
      {"block/14/l14-crate": S("block/14/l14-cratebare", l14_crate)},
      ("Emptied T.14.R.G. Supply Crate", "Cajón de Suministros T.14.R.G. Vaciado"), "block-l14-crate-*",
      "The supply crate prised open and empty."),
    J("14/l14-desk.json", "l14-desk", "l14-deskbare",
      {"block/14/l14-desk-supplies": S("block/14/l14-deskbare-supplies", l14_desk_supplies)},
      ("Reception Desk (Picked Over)", "Escritorio de Recepción (Saqueado)"), "block-l14-desk-supplies-*",
      "The reception desk's supplies section with the supplies gone and the drawers out.", states={"part": ["supplies"]}),
    J("14/l14-locker.json", "l14-locker", "l14-lockerbare",
      {"block/14/l14-locker-lower-closed": S("block/14/l14-lockerbare-lower", l14_locker),
       "block/14/l14-locker-lower-ajar": S("block/14/l14-lockerbare-lower", l14_locker)},
      ("Emptied Staff Lockers", "Casilleros del Personal Vaciados"), "block-l14-locker-*",
      "The staff lockers' lower half with both doors open and nothing inside.", states={"part": ["lower"]}),
    J("14/l14-knifecab.json", "l14-knifecab", "l14-knifecabbare",
      {"block/14/l14-knifecab-lower": S("block/14/l14-knifecabbare-lower", l14_cabinet, rust=True)},
      ("Emptied Cabinet of Knives", "Gabinete de Cuchillos Vaciado"), "block-l14-knifecab-*",
      "The knife cabinet's lower half with its doors open and its strips bare.", states={"part": ["lower"]}),
    J("14/l14-waitchair.json", "l14-waitchair", "l14-waitchairbare",
      {"block/14/l14-waitchair-soda": S("block/14/l14-waitchairbare-soda", l14_waitchair_soda)},
      ("Waiting Room Seat (Sticky Ring)", "Asiento de Sala de Espera (Mancha Pegajosa)"), "block-l14-waitchair-soda-*",
      "The waiting room seat after its soft drink was taken.", states={"kind": ["soda"]}),
    J("15/l15-locker.json", "l15-locker", "l15-lockerbare",
      {"block/15/l15-locker-lower-closed": S("block/15/l15-lockerbare-lower", l15_locker),
       "block/15/l15-locker-lower-ajar": S("block/15/l15-lockerbare-lower", l15_locker)},
      ("Emptied Steel Locker", "Casillero de Acero Vaciado"), "block-l15-locker-*",
      "The steel locker's lower half with both doors open and nothing inside.", states={"part": ["lower"]}),
    J("36/l36-luggage.json", "l36-luggage", "l36-luggagebare",
      {"block/36/l36-luggage-duffel": S("block/36/l36-luggagebare-duffel", l36_duffel),
       "block/36/l36-luggage-garment": S("block/36/l36-luggagebare-garment", l36_garment),
       "block/36/l36-luggage-spin0": S("block/36/l36-luggagebare-spin0", l36_spinner),
       "block/36/l36-luggage-spin1": S("block/36/l36-luggagebare-spin1", l36_spinner),
       "block/36/l36-luggage-upright": S("block/36/l36-luggagebare-upright", l36_upright)},
      ("Rifled Luggage", "Equipaje Registrado"), "block-l36-luggage-*",
      "Unclaimed luggage opened and gone through."),
    J("188/l188-housekeepingcart.json", "l188-housekeepingcart", "l188-housekeepingcartbare",
      {"block/188/l188-housekeepingcart": S("block/188/l188-housekeepingcartbare", l188_cart)},
      ("Picked-Over Housekeeping Cart", "Carrito de Limpieza Saqueado"), "block-l188-housekeepingcart-*",
      "The housekeeping cart picked over."),
    J("188/l188-minibar.json", "l188-minibar", "l188-minibarbare",
      {"block/188/l188-minibar": S("block/188/l188-minibarbare", l188_minibar)},
      ("Emptied Minibar", "Minibar Vaciado"), "block-l188-minibar-*",
      "The minibar with its door open and nothing inside."),
    J("188/l188-nightstand.json", "l188-nightstand", "l188-nightstandbare",
      {"block/188/l188-nightstand-on": S("block/188/l188-nightstandbare-on", l188_nightstand),
       "block/188/l188-nightstand-off": S("block/188/l188-nightstandbare-off", l188_nightstand)},
      ("Emptied Nightstand", "Buró Vaciado"), "block-l188-nightstand-*",
      "The nightstand with its drawer pulled out and empty."),
    J("188/l188-wardrobe.json", "l188-wardrobe", "l188-wardrobebare",
      {"block/188/l188-wardrobe-lower": S("block/188/l188-wardrobebare-lower", l188_wardrobe_lower),
       "block/188/l188-wardrobe-upper": S("block/188/l188-wardrobebare-upper", l188_wardrobe_upper)},
      ("Rifled Wardrobe", "Armario Registrado"), "block-l188-wardrobe-*",
      "The wardrobe gone through: the robes off the rail, one left on its floor."),
    J("3999/l3999-lostfound.json", "l3999-lostfound", "l3999-lostfoundbare",
      {"block/3999/l3999-lostfound": S("block/3999/l3999-lostfoundbare", l3999_lostfound)},
      ("Emptied Lost and Found", "Objetos Perdidos (Vacío)"), "block-l3999-lostfound-*",
      "The Lost and Found bin with its lid open and nothing in it."),
    J("3999/l3999-prizecase.json", "l3999-prizecase", "l3999-prizecasebare",
      {"block/3999/l3999-prizecase": S("block/3999/l3999-prizecasebare", l3999_prizecase)},
      ("Smashed Prize Case", "Vitrina de Premios Rota"), "block-l3999-prizecase-*",
      "The prize case smashed open and empty."),
    J("3999/l3999-trashbin.json", "l3999-trashbin", "l3999-trashbinbare",
      {"block/3999/l3999-trashbin": S("block/3999/l3999-trashbinbare", l3999_trashbin)},
      ("Emptied Trash Bin", "Bote de Basura Vacío"), "block-l3999-trashbin",
      "The trash bin with its lid up and nothing in it."),
    J("3999/l3999-ticketpile.json", "l3999-ticketpile", "l3999-ticketpilebare",
      {"block/3999/l3999-ticketpile": S("block/3999/l3999-ticketpilebare", l3999_ticketpile)},
      ("Scooped-Out Ticket Tray", "Charola de Boletos Vaciada"), "block-l3999-ticketpile",
      "The ticket tray scooped out, a few strips left."),
    J("3999/l3999-cabinet-dead.json", "l3999-cabinet", "l3999-cabinet-deadbare",
      {"block/3999/l3999-cabinet-dead": S("block/3999/l3999-cabinet-deadbare", l3999_cabinet_dead)},
      ("Dead Arcade Cabinet (Coin Box Empty)", "Gabinete de Arcade Muerto (Alcancía Vacía)"), "block-l3999-cabinet-dead-*",
      "The dead arcade cabinet with its coin door prised open and its cash box out and empty."),
    J("52/l52-desk.json", "l52-desk", "l52-deskbare",
      {"block/52/l52-desk": S("block/52/l52-deskbare", l52_desk)},
      ("School Desk (Lid Up)", "Pupitre Escolar (Tapa Levantada)"), "block-l52-desk-*",
      "The school desk with its lid up and the box under it empty."),
    J("974/l974-closetrod.json", "l974-closetrod", "l974-closetrodbare",
      {"block/974/l974-closetrod": S("block/974/l974-closetrodbare", l974_closetrod)},
      ("Bare Closet Rod", "Barra de Clóset Vacía"), "block-l974-closetrod-*",
      "The closet rod with the clothes taken, bare hangers left."),
    J("974/l974-nightstand.json", "l974-nightstand", "l974-nightstandbare",
      {"block/974/l974-nightstand": S("block/974/l974-nightstandbare", l974_nightstand)},
      ("Emptied Bedside Table", "Mesita de Noche Vaciada"), "block-l974-nightstand-*",
      "The bedside table with its drawer out and empty and its bottle knocked over."),
    J("974/l974-plushheap.json", "l974-plushheap", "l974-plushheapbare",
      {"block/974/l974-plushheap-a": S("block/974/l974-plushheapbare-a", l974_plushheap, 4,
                                       ((8.2, 0, 3.8), {"rx": 90}), (0, 10, 21, 30, 36)),
       "block/974/l974-plushheap-b": S("block/974/l974-plushheapbare-b", l974_plushheap, 3,
                                       ((12, 0, 4.3), {"rx": 90}), (0, 9, 20, 30))},
      ("Last Plushie", "Último Peluche"), "block-l974-plushheap-*",
      "The heap of plushies carried off, one left fallen over."),
    J("run/run-bedside.json", "run-bedside", "run-bedsidebare",
      {"block/run/run-bedside": S("block/run/run-bedsidebare", run_bedside)},
      ("Emptied Bedside Table", "Mesita de Noche Vaciada"), "block-run-bedside-*",
      "The bedside cabinet with its drawer out and its door open, empty."),
    J("run/run-boxes.json", "run-boxes", "run-boxesbare",
      {"block/run/run-boxes": S("block/run/run-boxesbare", run_boxes)},
      ("Opened Boxes", "Cajas Abiertas"), "block-run-boxes-*",
      "The boxes opened and emptied, one torn flat."),
    J("run/run-crashcart.json", "run-crashcart", "run-crashcartbare",
      {"block/run/run-crashcart": S("block/run/run-crashcartbare", run_crashcart)},
      ("Emptied Crash Cart", "Carrito de Emergencias Vaciado"), "block-run-crashcart-*",
      "The crash cart with its drawers out and empty."),
    J("run/run-medcabinet.json", "run-medcabinet", "run-medcabinetbare",
      {"block/run/run-medcabinet": S("block/run/run-medcabinetbare", run_medcabinet)},
      ("Emptied Medicine Cabinet", "Gabinete de Medicinas Vaciado"), "block-run-medcabinet-*",
      "The wall medicine cabinet with its door open on bare shelves."),
    J("run/run-safeshelf.json", "run-safeshelf", "run-safeshelfbare",
      {"block/run/run-safeshelf": S("block/run/run-safeshelfbare", run_safeshelf)},
      ("Emptied Shelf", "Estante Vaciado"), "block-run-safeshelf-*",
      "The safe room's wire shelf cleared."),
    J("run/run-shelf.json", "run-shelf", "run-shelfbare",
      {"block/run/run-shelf-standing-lower": S("block/run/run-shelfbare-standing-lower", run_shelf, "standing-lower"),
       "block/run/run-shelf-standing-upper": S("block/run/run-shelfbare-standing-upper", run_shelf, "standing-upper"),
       "block/run/run-shelf-fallen-a": S("block/run/run-shelfbare-fallen-a", run_shelf, "fallen-a"),
       "block/run/run-shelf-fallen-b": S("block/run/run-shelfbare-fallen-b", run_shelf, "fallen-b")},
      ("Picked-Over Steel Shelving", "Estantería de Acero Saqueada"), "block-run-shelf-*",
      "The steel shelving with its boxes opened and emptied."),
    J("run/run-tray.json", "run-tray", "run-traybare",
      {"block/run/run-tray-bar": S("block/run/run-traybare-bar", run_tray, "bar"),
       "block/run/run-tray-water": S("block/run/run-traybare-water", run_tray, "water")},
      ("Empty Supply Tray", "Charola de Suministros Vacía"), "block-run-tray-*",
      "The supply tray taken from: a wrapper or a cap left."),
    J("end/end-shelf.json", "end-shelf", "end-shelfbare",
      {"block/end/end-shelf-books-lower": S("block/end/end-shelfbare-books-lower", end_shelves),
       "block/end/end-shelf-books-upper": S("block/end/end-shelfbare-books-upper", end_shelves)},
      ("Shelving (Books Taken)", "Estantería (Libros Llevados)"), "block-end-shelf-books-*",
      "The shelving with its books taken, one left lying.", states={"kind": ["books"]}),
    J("end/end-wallshelf.json", "end-wallshelf", "end-wallshelfbare",
      {"block/end/end-wallshelf-books-lower": S("block/end/end-wallshelfbare-books-lower", end_shelves),
       "block/end/end-wallshelf-books-upper": S("block/end/end-wallshelfbare-books-upper", end_shelves)},
      ("Wall Shelving (Books Taken)", "Estantería de Pared (Libros Llevados)"), "block-end-wallshelf-*",
      "The wall shelving with its books taken, one left lying.", states={"kind": ["books"]}),
    J("end/end-tallshelf.json", "end-tallshelf", "end-tallshelfbare",
      {"block/end/end-tallshelf-books-base": S("block/end/end-tallshelfbare-books-base", end_shelves),
       "block/end/end-tallshelf-books-mid1": S("block/end/end-tallshelfbare-books-mid1", end_shelves),
       "block/end/end-tallshelf-books-mid2": S("block/end/end-tallshelfbare-books-mid2", end_shelves),
       "block/end/end-tallshelf-books-crown": S("block/end/end-tallshelfbare-books-crown", end_shelves)},
      ("Library Stack (Books Taken)", "Estante de Biblioteca (Libros Llevados)"), "block-end-tallshelf-books-*",
      "The library stack with its books taken, one left lying.", states={"kind": ["books"]}),
    J("end/end-catalogue.json", "end-catalogue", "end-cataloguebare",
      {"block/end/end-catalogue-shut": S("block/end/end-cataloguebare", end_catalogue),
       "block/end/end-catalogue-open": S("block/end/end-cataloguebare", end_catalogue)},
      ("Rifled Card Catalogue", "Catálogo de Tarjetas Registrado"), "block-end-catalogue-*",
      "The card catalogue with its drawers out and empty."),
    J("end/end-stock.json", "end-stock", "end-stockbare",
      {"block/end/end-stock-pallet": S("block/end/end-stockbare-pallet", end_stock_pallet)},
      ("Broken-Into Stock", "Mercancía Saqueada"), "block-end-stock-pallet-*",
      "The wrapped pallet slit open and half unloaded.", states={"kind": ["pallet"]}),
    J("120/l120-shelf.json", "l120-shelf", "l120-shelfbare",
      {"block/120/l120-shelf-lower": S("block/120/l120-shelfbare-lower", l120_shelf)},
      ("Picked-Over Steel Shelving", "Estantería de Acero Saqueada"), "block-l120-shelf-*",
      "The steel shelving's lower half picked over.", states={"part": ["lower"]}),
    J("47/l47-bookcase.json", "l47-bookcase", "l47-bookcasebare",
      {"block/47/bookcase-lower-a": S("block/47/bookcasebare-lower-a", l47_bookcase),
       "block/47/bookcase-lower-b": S("block/47/bookcasebare-lower-b", l47_bookcase),
       "block/47/bookcase-upper-a": S("block/47/bookcasebare-upper-a", l47_bookcase),
       "block/47/bookcase-upper-b": S("block/47/bookcasebare-upper-b", l47_bookcase)},
      ("The Order's Shelves (Taken From)", "Estantes de la Orden (Saqueados)"), "block-l47-bookcase-*",
      "The Order's bookcase with its scrolls and most of its books taken."),
    J("47/l47-shelf.json", "l47-shelf", "l47-shelfbare", {},
      ("The Order's Shelves (Taken From)", "Estantes de la Orden (Saqueados)"), "block-l47-shelf-*",
      "The Order's shelf block with its books, jars and skulls taken, one skull left.",
      textures=lambda v: {f: ({"base": "block/47/shelfbare"} if t.get("base") == "block/47/shelf" else t) for f, t in v.items()}),
]


# ---------------------------------------------------------------- lang


LANG_FILES = (("en.json", 0), ("es-419.json", 1), ("es-es.json", 1))


def merge_lang(jobs):
    """Each new name directly after the original's own name key, in the file's own line ending and BOM."""
    for fname, col in LANG_FILES:
        path = os.path.join(ASSETS, "lang", fname)
        raw = open(path, "rb").read()
        bom = raw.startswith(b"\xef\xbb\xbf")
        text = raw[3:].decode("utf-8") if bom else raw.decode("utf-8")
        nl = "\r\n" if "\r\n" in text else "\n"
        lines = text.split(nl)
        for job in jobs:
            key = ("block-%s-*" if gs_has_variants(job) else "block-%s") % job["code"]
            line = '\t"%s": %s,' % (key, json.dumps(job["name"][col], ensure_ascii=False))
            lines = [ln for ln in lines if not ln.lstrip().startswith('"%s":' % key)]
            at = [i for i, ln in enumerate(lines) if ln.lstrip().startswith('"%s":' % job["after"])]
            assert at, (fname, job["after"])
            lines.insert(at[0] + 1, line)
        out = nl.join(lines).encode("utf-8")
        with open(path, "wb") as f:
            f.write((b"\xef\xbb\xbf" if bom else b"") + out)
        print("merged", len(jobs), "names into lang/" + fname)


def gs_has_variants(job):
    orig = gs.load_json("blocktypes", *job["file"].split("/"))
    return bool(orig.get("variantgroups"))


# ---------------------------------------------------------------- run


def main():
    # gen_run.py's clear-up keeps these by this list: one missing from it would be deleted
    assert set(TEXTURES) == set(emptied_owned.TEXTURES), "tools/emptied_owned.py TEXTURES differs from this script's"
    for rel, fn in TEXTURES.items():
        gs.save_png(fn(), tuple((rel + ".png").split("/")))
    for job in JOBS:
        done = set()
        for src, (dst, build) in job["shapes"].items():
            if dst in done:
                continue
            done.add(dst)
            base = gs.load_json("shapes", *(src + ".json").split("/"))
            shape = build(base)
            gs.write_json(shape, ("shapes",) + tuple((dst + ".json").split("/")), None)
        job["shapes"] = {k: v[0] for k, v in job["shapes"].items()}
        make_blocktype(job)
    merge_lang(JOBS)


if __name__ == "__main__":
    main()
