"""Emptied looks, set A: what a searched prop turns into (config/searchables.json "emptied") for the boxes, chests,
desks, drawers, cabinets, shelves and bags of Levels 1, 2, 4, 5, 7 and the detail props.

Run: bash tools/locked.sh run python tools/gen_emptied_a.py     (re-runnable and deterministic; reads the original
blocktypes and shapes, writes only new files, and merges the lang lines into en.json, es-419.json and es-es.json, each
pair directly after the original block's own name)

    seachest            -> seachestopen         (lid up on a wet, empty hold; the strongbox's lid forced back)
    wreckcrate          -> wreckcrateopen       (lid boards pried up, one leant against the side, an empty hold)
    desk                -> deskbare             (top drawer out, the bottom one dumped on the floor, the papers gone)
    filingcabinet       -> filingcabinetbare    (top drawer run right out, the middle one part way, bare rails)
    wardrobe            -> wardrobebare         (both doors open on a bare rail and one hanger)
    nightstand          -> nightstandbare       (the drawer pulled out and empty; the lamp stays)
    machinecabinet(feed)-> machinecabinet(feed)bare (the service hatch dropped open on cut wires)
    writingdesk         -> writingdeskbare      (both drawers out, paper and ink gone; the lamp stays)
    receptiondesk       -> receptiondeskbare    (ledger gone, a drawer behind the counter out, the other on the floor)
    officebookshelf     -> officebookshelfbare  (cleared, one binder fallen over)
    hotelbookshelf      -> hotelbookshelfbare   (most books gone, the few left fallen over)
    medcabinet          -> medcabinetbare       (all four doors open on bare shelves)
    clothesrack         -> clothesrackbare      (empty hangers)
    dresser             -> dresserbare          (two drawers pulled out and empty)
    toolbox             -> toolboxopen          (lid up, empty inside)
    toolshelf           -> toolshelfbare        (bare pegboard, a tin on its side, the box's lid knocked off)
    toolrack            -> toolrackbare         (empty straps)
    snackshelf          -> snackshelfbare       (picked clean, a few crushed packets)
    backpack            -> backpackopen         (slumped, flap thrown open, turned out)
    toybox              -> toyboxopen           (lid up, empty)
    seedsacks           -> seedsacksopen        (slit, slumped and shaken out)
    suitcase            -> suitcaseopen         (laid flat and opened on its bare lining)

supplybox and crate need nothing new: the world's own picked-over looks, supplybox-torn and crate-open, are what a searched
one becomes.

Each new blocktype is the original with its code, shapes and drops changed (and its selection box, where a drawer or lid
now stands out); its drops are the original's rows that the search table counts as what the prop is made of (never what
was in it). Shared helpers come from tools/gen_stripped.py.
"""
import copy
import fnmatch
import json
import math
import os
import random
import re

from PIL import Image, ImageEnhance

import gen_stripped as gs
from gen_stripped import box, back_face, r, write_json, save_png, tex_path, boxes_by_side, BY_SIDE

ASSETS = gs.ASSETS
HOLLOW = "backrooms:block/detail/emptied-hollow"
WOODIN = "backrooms:block/detail/cabinetbare-inside"
MAHOGIN = "backrooms:block/level5/mahogany-inside"
WETIN = "backrooms:block/detail/wetwood-inside"


# ---------------------------------------------------------------- textures


def hollow_texture():
    """The dark of an opening seen from outside (a drawer's slot, a bag's mouth): nearly black, a warm cast, darkest at the
    rim where the lip shades it, with a little dust. 32 x 32, laid over a whole opening (uv 0..16)."""
    S = 32
    rng = random.Random(7301)
    img = Image.new("RGBA", (S, S))
    px = img.load()
    c = (S - 1) / 2
    for y in range(S):
        for x in range(S):
            d = max(abs(x - c), abs(y - c)) / c  # 0 centre .. 1 rim
            k = 1.0 - 0.55 * d ** 2.2 + rng.uniform(-0.06, 0.06)
            k -= 0.18 * (1 - y / S) ** 3  # the top is under the lip
            v = (36 * k, 29 * k, 23 * k)
            px[x, y] = tuple(max(0, int(q)) for q in v) + (255,)
    for _ in range(18):  # dust
        x, y = rng.randrange(4, S - 4), rng.randrange(8, S - 3)
        px[x, y] = (58, 50, 42, 255)
    return img


def mahogany_inside_texture():
    """The inside of the mahogany furniture (wardrobe, nightstand, writing desk drawers): the mahogany darker and duller,
    with a grain of dust."""
    img = Image.open(tex_path("block/level5/mahogany")).convert("RGB")
    img = ImageEnhance.Brightness(img).enhance(0.66)
    img = ImageEnhance.Color(img).enhance(0.8)
    rng = random.Random(7302)
    px = img.load()
    for _ in range(40):
        x, y = rng.randrange(img.width), rng.randrange(img.height)
        px[x, y] = tuple(min(255, v + 12) for v in px[x, y])
    return img.convert("RGBA")


def wetwood_inside_texture():
    """The inside of the sea chest and the waterlogged crate: wetwood in the dark of the hold, a few pale salt flecks."""
    img = Image.open(tex_path("block/detail/wetwood")).convert("RGB")
    img = ImageEnhance.Brightness(img).enhance(0.52)
    rng = random.Random(7303)
    px = img.load()
    for _ in range(14):
        x, y = rng.randrange(img.width), rng.randrange(img.height)
        px[x, y] = (70, 66, 58)
    return img.convert("RGBA")


# ---------------------------------------------------------------- shape helpers


def els_of(base):
    return copy.deepcopy(base["elements"])


def named(base):
    return {e["name"]: copy.deepcopy(e) for e in base["elements"]}


def drop(els, *prefixes):
    return [e for e in els if not e["name"].startswith(prefixes)]


def pick(els, *prefixes):
    return [copy.deepcopy(e) for e in els if e["name"].startswith(prefixes)]


def shift(e, dx=0.0, dy=0.0, dz=0.0):
    e = copy.deepcopy(e)
    d = (dx, dy, dz)
    e["from"] = [r(v + d[i]) for i, v in enumerate(e["from"])]
    e["to"] = [r(v + d[i]) for i, v in enumerate(e["to"])]
    if "rotationOrigin" in e:
        e["rotationOrigin"] = [r(v + d[i]) for i, v in enumerate(e["rotationOrigin"])]
    return e


def rotated(e):
    return any(e.get(k) for k in ("rotationX", "rotationY", "rotationZ"))


def turn(els, origin, rx=0, ry=0, rz=0):
    """The same rotation for parts that have none of their own (a door and its handle, a loose drawer)."""
    out = []
    for e in els:
        assert not rotated(e), e["name"]
        e = copy.deepcopy(e)
        e["rotationOrigin"] = [r(v) for v in origin]
        for k, v in (("rotationX", rx), ("rotationY", ry), ("rotationZ", rz)):
            if v:
                e[k] = v
        out.append(e)
    return out


def swing(parent, kids, origin, rx=0, ry=0, rz=0):
    """A hinged part whose pieces turn together, some already turned on their own (vent blades, a hasp): the first piece
    carries the rotation and the others ride on it as children (placed relative to its from)."""
    assert not rotated(parent), parent["name"]
    p = turn([parent], origin, rx, ry, rz)[0]
    f = p["from"]
    p["children"] = [shift(k, -f[0], -f[1], -f[2]) for k in kids]
    return p


def hole(name, x1, y1, x2, y2, z, facing="north"):
    """The dark of an opening, laid just in front of the face it is cut in."""
    t = 0.06
    zz = (z - t, z) if facing == "north" else (z, z + t)
    e = box(name, (x1, y1, zz[0]), (x2, y2, zz[1]), "hollow", faces=[facing])
    e["faces"][facing]["uv"] = [0, 0, 16, 16]
    return e


def hole_up(name, x1, z1, x2, z2, y):
    e = box(name, (x1, y, z1), (x2, y + 0.06, z2), "hollow", faces=["up"])
    e["faces"]["up"]["uv"] = [0, 0, 16, 16]
    return e


def open_box(p, frm, to, t, out, inn, out_by=None, rim=True, floor_in=None, flip=False):
    """A box with no top: floor and four walls of thickness t, `out` outside and `inn` inside. out_by overrides the
    outside texture (and uv) of a side: {"north": ("key", [u1, v1, u2, v2])}. flip: open side down (a closed lid)."""
    if flip:
        els = open_box(p, frm, to, t, out, inn, out_by, rim, floor_in)
        ya, yb = frm[1], to[1]
        for e in els:
            e["from"][1], e["to"][1] = r(ya + yb - e["to"][1]), r(ya + yb - e["from"][1])
            f = e["faces"]
            up, down = f.pop("up", None), f.pop("down", None)
            if up:
                f["down"] = up
            if down:
                f["up"] = down
        return els
    (x1, y1, z1), (x2, y2, z2) = frm, to
    out_by = out_by or {}

    def o(side):
        return out_by.get(side, (out, None))[0]

    els = [
        box(p + "Floor", (x1, y1, z1), (x2, y1 + t, z2), out, up=floor_in or inn, faces=["up", "down"]),
        box(p + "WallN", (x1, y1, z1), (x2, y2, z1 + t), out, sides={"north": o("north"), "south": inn, "east": out, "west": out},
            faces=["north", "south", "east", "west", "up"] if rim else ["north", "south", "east", "west"]),
        box(p + "WallS", (x1, y1, z2 - t), (x2, y2, z2), out, sides={"north": inn, "south": o("south"), "east": out, "west": out},
            faces=["north", "south", "east", "west", "up"] if rim else ["north", "south", "east", "west"]),
        box(p + "WallW", (x1, y1, z1 + t), (x1 + t, y2, z2 - t), out, sides={"west": o("west"), "east": inn},
            faces=["west", "east", "up"] if rim else ["west", "east"]),
        box(p + "WallE", (x2 - t, y1, z1 + t), (x2, y2, z2 - t), out, sides={"east": o("east"), "west": inn},
            faces=["west", "east", "up"] if rim else ["west", "east"]),
    ]
    names = {"north": 1, "south": 2, "west": 3, "east": 4}
    for side, (key, uv) in out_by.items():
        if uv:
            els[names[side]]["faces"][side]["uv"] = list(uv)
    return els


def drawer_box(p, x1, x2, y1, y2, za, zb, out, inn, w=0.4):
    """The sides and bottom of a drawer standing out of its slot between za and zb (its front is drawn apart)."""
    return [
        box(p + "SideW", (x1, y1, za), (x1 + w, y2, zb), out, sides={"west": out, "east": inn}, faces=["west", "east", "up"]),
        box(p + "SideE", (x2 - w, y1, za), (x2, y2, zb), out, sides={"east": out, "west": inn}, faces=["west", "east", "up"]),
        box(p + "Bottom", (x1, y1, za), (x2, y1 + w, zb), out, up=inn, faces=["up", "down"]),
    ]


def hanger(p, x, zc, ytop, tex="chrome"):
    """An empty coat hanger (in the y-z plane at x) hooked over a rail whose top is at ytop, centred on z zc."""
    yb = ytop - 3.9  # the bottom bar
    half, rise = 2.4, 2.05
    ln = math.hypot(half, rise)
    ang = round(math.degrees(math.atan2(rise, half)), 2)
    t = 0.15
    return [
        box(p + "Bar", (x - t, yb, zc - half), (x + t, yb + 0.3, zc + half), tex),
        box(p + "ShN", (x - t, yb, zc - half), (x + t, yb + 0.3, zc - half + ln), tex, rot=(-ang, 0, 0), origin=[x, yb + 0.15, zc - half]),
        box(p + "ShS", (x - t, yb, zc + half - ln), (x + t, yb + 0.3, zc + half), tex, rot=(ang, 0, 0), origin=[x, yb + 0.15, zc + half]),
        box(p + "Neck", (x - t, yb + rise, zc - 0.15), (x + t, ytop + 0.4, zc + 0.15), tex),
        box(p + "Hook", (x - t, ytop + 0.4, zc - 0.9), (x + t, ytop + 0.7, zc + 0.15), tex),
    ]


def shape_of(textures, elements, base):
    s = gs.shape_file(textures, elements, base)
    used = set()

    def walk(es):
        for e in es:
            for f in e.get("faces", {}).values():
                used.add(f["texture"][1:])
            walk(e.get("children", []))
    walk(s["elements"])
    missing = used - set(s["textures"])
    assert not missing, missing
    s["textures"] = {k: v for k, v in s["textures"].items() if k in used}
    return s


def tex_plus(base, **more):
    t = dict(base["textures"])
    for k, v in more.items():
        t[k] = v
    return t


# ---------------------------------------------------------------- the shapes


def seachest_twilight(base):
    by = named(base)
    els = open_box("Hold", (1.5, 0, 3), (14.5, 8, 13), 0.75, "l7wreckboards", "inside")
    els += [by["BecketW"], by["BecketE"]]
    lidparts = [by["LidTop"], by["Hasp"], by["StrapT0"], by["StrapT1"]]
    for i in (0, 1):  # the straps part at the lid's edge: the body keeps its lower length
        f, b = by["StrapF%d" % i], by["StrapB%d" % i]
        for s in (f, b):
            lo = copy.deepcopy(s)
            lo["to"][1] = 8
            els.append(lo)
            hi = copy.deepcopy(s)
            hi["from"][1] = 8
            hi["name"] = s["name"] + "Lid"
            lidparts.append(hi)
    # the lid thrown back past upright on its back edge
    els.append(swing(by["Lid"], lidparts, [8, 8, 12.4], rx=104))
    return shape_of(tex_plus(base, inside=WETIN), els, base)


def seachest_midnight(base):
    by = named(base)
    els = open_box("Hold", (2, 0, 3.5), (14, 7, 12.5), 0.6, "metaldark", "metaldark", floor_in="hollow")
    els[0]["faces"]["up"]["uv"] = [0, 0, 16, 16]
    els += [by["Dial"]] + [by["Corner%d" % i] for i in range(4)]
    for e in els:
        if e["name"].startswith("Corner"):
            e["to"][1] = 7.75
    # the rim band as a frame, so the hold shows
    w = 0.85
    els += [box("SeamN", (1.75, 7, 3.25), (14.25, 7.75, 3.25 + w), "rust"),
            box("SeamS", (1.75, 7, 12.75 - w), (14.25, 7.75, 12.75), "rust"),
            box("SeamW", (1.75, 7, 3.25 + w), (1.75 + w, 7.75, 12.75 - w), "rust", faces=["west", "east", "up", "down"]),
            box("SeamE", (14.25 - w, 7, 3.25 + w), (14.25, 7.75, 12.75 - w), "rust", faces=["west", "east", "up", "down"])]
    # the lid forced back past upright, a dent of rust where the lock was
    lid = by["Lid"]
    kids = [by["HandleL"], by["HandleR"], by["Grip"], box("Pried", (7, 7.6, 3.3), (9, 9.6, 3.55), "rust")]
    els.append(swing(lid, kids, [8, 7.75, 11.6], rx=112))
    return shape_of(tex_plus(base, hollow=HOLLOW), els, base)


def wreckcrate(base):
    by = named(base)
    els = [by[k] for k in by if k.startswith(("Post", "Rail"))]
    els += open_box("Hold", (1.5, 0.5, 1.5), (14.5, 12.4, 14.5), 0.6, "l7wreckboards", "inside", floor_in="hollow")
    els[-5]["faces"]["up"]["uv"] = [0, 0, 16, 16]
    # the lid boards: one pried up on its far edge, one off and leant against the west side, the third gone
    els += turn([by["LidA"]], [8, 12.9, 1.5], rx=-38)
    b = by["LidB"]
    lean = box("LidBLeant", (0.1, 0, 4.2), (0.6, 8.5, 8.2), "l7wreckboards", rot=(0, 0, -7), origin=[0.6, 0, 6])
    for f in lean["faces"].values():
        f["uv"] = [0, 0, 4, 8.5]
    els.append(lean)
    return shape_of(tex_plus(base, inside=WETIN, hollow=HOLLOW), els, base)


def desk(base):
    els = drop(els_of(base), "Papers", "Drawer0", "Pull0", "Drawer2", "Pull2")
    tex = tex_plus(base, hollow=HOLLOW, inside=WOODIN)
    zf = 2.75  # the pedestal's face
    # the top drawer run out two units
    p = 2.0
    els += [shift(e, dz=-p) for e in pick(base["elements"], "Drawer2", "Pull2")]
    els += drawer_box("D2", 10.9, 13.6, 8.3, 10.6, zf - p, zf, "lamv", "inside")
    # the bottom drawer pulled right out and dropped in the knee space, on its side a little
    w, h, d = 3.5, 3.0, 7.0
    x0, z0 = 4.4, 3.6
    loose = open_box("Loose", (x0, 0, z0), (x0 + w, h, z0 + d), 0.4, "lamv", "inside")
    pulls = [shift(e, dx=x0 - 10.5, dy=-1.0, dz=z0 - 2.0) for e in pick(base["elements"], "Pull0")]
    loose += pulls
    els += turn(loose, [x0 + w / 2, 0, z0 + d / 2], ry=-24)
    els += [hole("SlotLow", 10.75, 0.75, 13.75, 4.25, zf), hole("SlotTop", 10.75, 8.0, 13.75, 11.25, zf)]
    return shape_of(tex, els, base)


def filingcabinet(base):
    els = drop(els_of(base), "Drawer1", "Pull1", "Label1", "Drawer2", "Pull2", "Label2", "Lock")
    tex = tex_plus(base, hollow=HOLLOW)
    zf = 2.5
    for i, p, (y1, y2) in ((2, 4.0, (10.9, 14.4)), (1, 1.75, (5.9, 9.4))):
        parts = pick(base["elements"], "Drawer%d" % i, "Pull%d" % i, "Label%d" % i) + (pick(base["elements"], "Lock") if i == 2 else [])
        els += [shift(e, dz=-p) for e in parts]
        els += drawer_box("D%d" % i, 2.8, 13.2, y1, y2, zf - p, zf, "filing", "metaldark", w=0.35)
        # the bare rails the files hung from
        els += [box("D%dRailW" % i, (3.2, y2 - 0.6, zf - p), (3.45, y2 - 0.35, zf), "metal"),
                box("D%dRailE" % i, (12.55, y2 - 0.6, zf - p), (12.8, y2 - 0.35, zf), "metal")]
        els.append(hole("Slot%d" % i, 2.5, y1 - 0.4, 13.5, y2 + 0.6, zf))
    return shape_of(tex, els, base)


def wardrobe(base):
    by = named(base)
    keep = ("Plinth", "PlinthFront", "SideL", "SideR", "Rail", "Head", "Cornice", "Cap")
    els = [by[k] for k in keep]
    tex = tex_plus(base, inside=MAHOGIN)
    # the carcass hollow: back, floor, ceiling and the inner sides
    els += [
        box("Back", (2, 2.75, 15), (14, 27.25, 16), "wood", sides={"north": "inside"}, faces=["north"]),
        box("Floor", (2, 2, 6), (14, 2.75, 15), "inside", faces=["up"]),
        box("Ceiling", (2, 27.25, 6), (14, 28, 15), "inside", faces=["down"]),
        box("InW", (2, 2.75, 6), (2.4, 27.25, 15), "inside", faces=["east"]),
        box("InE", (13.6, 2.75, 6), (14, 27.25, 15), "inside", faces=["west"]),
        box("CarcassBack", (2, 2, 15.5), (14, 28, 16), "wood", faces=["south"]),
        box("Rod", (2.4, 24.2, 10.2), (13.6, 24.7, 10.7), "brass"),
    ]
    els += hanger("Hanger", 5.2, 10.45, 24.7, tex="brass")
    left = [by[k] for k in by if k.startswith(("DoorL", "PullL"))]
    right = [by[k] for k in by if k.startswith(("DoorR", "PullR")) or k == "Escutcheon"]
    els += turn(left, [2.25, 0, 5.25], ry=72)
    els += turn(right, [13.75, 0, 5.25], ry=-58)
    return shape_of(tex, els, base)


def nightstand(base):
    els = drop(els_of(base), "DrawerPanel0", "PullBar", "PullPost")
    tex = tex_plus(base, hollow=HOLLOW, inside=MAHOGIN)
    p = 3.2
    els += [shift(e, dz=-p) for e in pick(base["elements"], "DrawerPanel0", "PullBar", "PullPost")]
    els += drawer_box("D", 3.6, 12.4, 7.0, 8.2, 4.0 - p, 4.0, "mahogany", "inside", w=0.35)
    els.append(hole("Slot", 3.4, 6.9, 12.6, 8.4, 4.0))
    return shape_of(tex, els, base)


def machinecabinet(base):
    by = named(base)
    door_names = [k for k in by if k.startswith(("Vent", "Handle"))]
    els = [e for e in els_of(base) if e["name"] not in door_names and e["name"] != "Body"]
    tex = tex_plus(base)
    zf = 4.5  # the body's face
    cav = (2.0, 2.0, 14.0, 7.125)  # x1 y1 x2 y2 of the hatch
    yb = 7.125
    # the body cut round the hatch: above, behind, and the frame beside and below it (cabpanel's uv runs u = 15 - x,
    # v = 14.25 - y)

    def panel_uv(x1, y1, x2, y2):
        return [r(15 - x2), r(14.25 - y2), r(15 - x1), r(14.25 - y1)]
    up = box("BodyUpper", (1, yb, zf), (15, 14.25, 16), "cabpaint", sides={"north": "cabpanel"}, down="cabdark", faces=["north", "east", "west", "south", "down"])
    up["faces"]["north"]["uv"] = panel_uv(1, yb, 15, 14.25)
    low = box("BodyLower", (1, 1, 8), (15, yb, 16), "cabpaint", sides={"north": "cabdark"}, faces=["north", "east", "west", "south", "down"])
    sw = box("BodySideW", (1, 1, zf), (2, yb, 8), "cabpaint", sides={"north": "cabpanel", "east": "cabdark"}, faces=["north", "east", "west", "down"])
    sw["faces"]["north"]["uv"] = panel_uv(1, 1, 2, yb)
    se = box("BodySideE", (14, 1, zf), (15, yb, 8), "cabpaint", sides={"north": "cabpanel", "west": "cabdark"}, faces=["north", "east", "west", "down"])
    se["faces"]["north"]["uv"] = panel_uv(14, 1, 15, yb)
    sb = box("BodySill", (2, 1, zf), (14, 2, 8), "cabpaint", sides={"north": "cabpanel"}, up="cabdark", faces=["north", "up", "down"])
    sb["faces"]["north"]["uv"] = panel_uv(2, 1, 14, 2)
    els += [up, low, sw, se, sb]
    # what is left inside: an empty mounting rail and cut wire ends
    els += [box("MountRail", (3, 3.8, 7.3), (13, 4.4, 8), "metal"),
            box("Clip0", (5, 3.6, 7.5), (5.6, 4.6, 8), "metal"), box("Clip1", (9.4, 3.6, 7.5), (10, 4.6, 8), "metal"),
            box("WireA", (4.2, 5.4, 7.4), (4.5, yb, 7.7), "cablampred"),
            box("WireB", (8.1, 4.9, 7.5), (8.4, yb, 7.8), "cabwarn"),
            box("WireC", (11.6, 5.8, 7.2), (11.9, yb, 7.5), "rust"),
            box("WireCEnd", (11.4, 5.5, 6.9), (11.75, 5.85, 7.5), "rust", rot=(0, 0, 30))]
    for e in els[-4:]:
        for f in e["faces"].values():
            f["uv"] = [7, 7, 9, 9]
    # the hatch fallen open on its bottom edge, resting on the floor
    hatch = box("Hatch", (2, 2, 4.0), (14, yb, 4.5), "cabpaint", sides={"north": "cabpanel", "south": "cabdark"})
    hatch["faces"]["north"]["uv"] = panel_uv(2, 2, 14, yb)
    els.append(swing(hatch, [by[k] for k in door_names], [8, 2, 4.0], rx=-113))
    return shape_of(tex, els, base)


def writingdesk(base):
    by = named(base)
    els = [by[k] for k in ("Top", "LegL1", "LegL2", "LampBase", "LampStem", "Shade")]
    tex = tex_plus(base, hollow=HOLLOW, inside=MAHOGIN)
    d = by["Drawers"]
    d["faces"].pop("north")
    els.append(d)
    zf = 6.0
    # the case's front frame round the two slots
    els += [box("FrameW", (10, 1, zf - 0.01), (10.4, 12, zf), "mahogany", faces=["north"]),
            box("FrameE", (14.6, 1, zf - 0.01), (15, 12, zf), "mahogany", faces=["north"]),
            box("FrameB", (10.4, 1, zf - 0.01), (14.6, 1.4, zf), "mahogany", faces=["north"]),
            box("FrameM", (10.4, 6.3, zf - 0.01), (14.6, 6.7, zf), "mahogany", faces=["north"]),
            box("FrameT", (10.4, 11.6, zf - 0.01), (14.6, 12, zf), "mahogany", faces=["north"])]
    for i, (y1, y2), p, knob in ((1, (6.7, 11.6), 3.6, "Knob1"), (2, (1.4, 6.3), 1.4, "Knob2")):
        front = box("Front%d" % i, (10.4, y1, zf - 0.6 - p), (14.6, y2, zf - p), "mahogany", sides={"south": "inside"})
        els.append(front)
        els.append(shift(by[knob], dz=-p - 0.6))
        els += drawer_box("D%d" % i, 10.7, 14.3, y1 + 0.3, y2 - 0.6, zf - p, zf, "mahogany", "inside", w=0.35)
        els.append(hole("Slot%d" % i, 10.4, y1, 14.6, y2, zf - 0.01))
    return shape_of(tex, els, base)


def receptiondesk(base):
    els = drop(els_of(base), "Ledger", "Modesty", "Drawer0", "Drawer1", "Pull0", "Pull1")
    tex = tex_plus(base, hollow=HOLLOW, inside=WOODIN)
    # the modesty panel stops either side of the pedestal, whose slots now show
    els += [box("ModestyW", (0, 3, 13.6), (1.4, 11.5, 14.2), "l4veneer"),
            box("ModestyE", (7.6, 3, 13.6), (16, 11.5, 14.2), "l4veneer"),
            box("PedBack", (1, 1.5, 13.6), (7.6, 11.5, 13.62), "l4veneer", faces=["south"])]
    zf = 13.6
    p = 1.0  # the low drawer run out towards the staff side
    els += [shift(e, dz=p) for e in pick(base["elements"], "Drawer0", "Pull0")]
    els += drawer_box("D0", 1.9, 7.1, 2.3, 5.3, zf, zf + p, "l4veneer", "inside", w=0.35)
    els += [hole("Slot0", 1.65, 2.0, 7.35, 6.0, zf + 0.04, facing="south"),
            hole("Slot1", 1.65, 6.5, 7.35, 10.9, zf + 0.04, facing="south")]
    # the top drawer pulled right out and dropped in the knee space
    w, h, d = 5.7, 3.9, 5.4
    x0, z0 = 9.3, 6.6
    loose = open_box("Loose", (x0, 0, z0), (x0 + w, h, z0 + d), 0.4, "l4veneer", "inside")
    loose += [shift(e, dx=x0 - 1.65, dy=-6.75 + 0.0, dz=z0 + d - 14.2) for e in pick(base["elements"], "Pull1")]
    els += turn(loose, [x0 + w / 2, 0, z0 + d / 2], ry=17)
    return shape_of(tex, els, base)


def officebookshelf(base):
    by = named(base)
    els = drop(els_of(base), "Binders", "Lying")
    # one binder left, fallen over against the side on the second shelf
    a, b = by["Binders2"], by["Binders2S"]
    for e in (a, b):
        e["from"], e["to"] = [3.6, 8.5, 9], [7.6, 14.5, 15]
    els += turn([a, b], [3.6, 8.5, 12], rz=25)
    lie = by["Lying"]
    els.append(shift(lie, dx=5, dy=-22.5, dz=0.4))
    return shape_of(tex_plus(base), els, base)


def hotelbookshelf(base):
    by = named(base)
    els = drop(els_of(base), "Book", "Flat")
    els += [by["Book1460_3"], by["Flat1463_0"], by["Book1462_5"]]
    lone = copy.deepcopy(by["Book1461_4"])  # one fallen flat on its side on the second shelf
    lone["name"] = "Fallen"
    els += turn([lone], [lone["to"][0], lone["from"][1], 12], rz=-90)
    return shape_of(tex_plus(base), els, base)


def medcabinet(base):
    by = named(base)
    keep = [k for k in by if k.startswith(("Foot", "Top", "Header", "Cross"))]
    els = [by[k] for k in keep]
    tex = tex_plus(base)
    E = "l11a-enamel"
    c = by["Carcass"]
    els.append(c)  # its outside (no north face of its own)
    # the frame round the four doors, its inner edges enamel
    F = "l11a-medframe"
    z1, z2 = 5.7, 6.0
    frame = [("StileW", 2.0, 1.6, 2.4, 18.2), ("StileE", 13.6, 1.6, 14.0, 18.2), ("Mullion", 7.85, 2.2, 8.15, 17.6),
             ("RailB", 2.4, 1.6, 13.6, 2.2), ("RailM", 2.4, 9.8, 13.6, 10.4), ("RailT", 2.4, 17.6, 13.6, 18.2),
             ("HeadFace", 2.0, 18.2, 14.0, 23.2)]
    for nm, x1, y1, x2, y2 in frame:
        els.append(box(nm, (x1, y1, z1), (x2, y2, z2), E, sides={"north": F}, faces=["north", "east", "west", "up", "down"]))
    # inside: bare white, a shelf in each compartment, a darker back
    zi = 6.0
    els += [box("InBack", (2.4, 2.2, 14.4), (13.6, 17.6, 14.5), E, faces=["north"]),
            box("InW", (2.0, 2.2, zi), (2.4, 17.6, 14.4), E, faces=["east"]),
            box("InE", (13.6, 2.2, zi), (14.0, 17.6, 14.4), E, faces=["west"]),
            box("InFloor", (2.4, 1.6, zi), (13.6, 2.2, 14.4), E, faces=["up"]),
            box("InDivide", (2.4, 9.8, zi), (13.6, 10.4, 14.4), E, faces=["up", "down"]),
            box("InTop", (2.4, 17.6, zi), (13.6, 18.2, 14.4), E, faces=["down"]),
            box("InMid", (7.85, 2.2, zi), (8.15, 17.6, 14.4), E, faces=["east", "west"]),
            box("ShelfL", (2.4, 5.8, 6.6), (13.6, 6.2, 14.4), "l11a-steel"),
            box("ShelfU", (2.4, 13.9, 6.6), (13.6, 14.3, 14.4), "l11a-steel")]
    for nm, hinge_x, ang in (("D00", 2.4, 108), ("D01", 13.6, -105), ("D10", 2.4, 84), ("D11", 13.6, -98)):
        parts = [by[k] for k in by if k.startswith(nm)]
        if nm == "D01":
            parts.append(by["Lock"])
        parts = [back_face(copy.deepcopy(p), E) if p["name"] == nm else p for p in parts]
        els += turn(parts, [hinge_x, 0, 5.5], ry=ang)
    return shape_of(tex, els, base)


def clothesrack(base):
    els = drop(els_of(base), "Coat")
    els += hanger("HangerA", 4.4, 8.0, 25.0) + hanger("HangerB", 11.2, 8.0, 25.0)
    return shape_of(tex_plus(base), els, base)


def dresser(base):
    by = named(base)
    els = [by["Body"], by["Front"]]
    tex = tex_plus(base, hollow=HOLLOW, inside=WOODIN)
    zf = 4.0
    # dresserfront: drawers in uv rows 1-5, 6-10, 11-15 and columns 1-15; the face runs x 15..1 (u 0..16), y 15..0 (v 0..16)
    for i, (v1, v2), p in ((0, (1, 5), 3.2), (1, (6, 10), 1.6)):
        x1, x2 = 15 - 15 * 14 / 16, 15 - 1 * 14 / 16
        y1, y2 = 15 - v2 * 15 / 16, 15 - v1 * 15 / 16
        els.append(hole("Slot%d" % i, x1, y1, x2, y2, zf))
        front = box("Front%d" % i, (x1, y1, zf - 0.7 - p), (x2, y2, zf - p), "dresserwood", sides={"north": "dresserfront", "south": "inside"})
        front["faces"]["north"]["uv"] = [1, v1, 15, v2]
        els.append(front)
        els += drawer_box("D%d" % i, x1 + 0.4, x2 - 0.4, y1 + 0.3, y2 - 0.6, zf - p, zf, "dresserwood", "inside", w=0.35)
    return shape_of(tex, els, base)


def toolbox(base):
    by = named(base)
    els = open_box("Tray", (3.0, 0.0, 5.0), (13.0, 5.04, 11.0), 0.55, "l1toolred", "l1black", floor_in="hollow")
    els[0]["faces"]["up"]["uv"] = [0, 0, 16, 16]
    els += [by[k] for k in ("TbCatch0", "TbCatch1", "TbHinge0", "TbHinge1")]
    lid = [by[k] for k in by if k.startswith(("TbLid", "TbRib", "TbPost", "TbGrip", "TbHasp"))]
    els += turn(lid, [8, 5.04, 11.1], rx=104)
    return shape_of(tex_plus(base, hollow=HOLLOW), els, base)


def toolshelf(base):
    by = named(base)
    els = drop(els_of(base), "Hammer", "Saw", "Spanner", "Pliers", "Hack", "Nails", "Coil", "TinA", "TinB", "TinC", "TinD", "BoxLid", "BoxHandle")
    tex = tex_plus(base, hollow=HOLLOW)
    els.append(hole_up("BoxEmpty", 2.6, 11.0, 8.2, 14.2, 5.4))
    # the box's lid knocked off onto the shelf above
    els += turn([shift(by["BoxLid"], dy=2.5), shift(by["BoxHandle"], dy=2.5)], [5.4, 7.9, 12.6], ry=-16)
    # one tin on its side, rolled to the front
    tin = by["TinA"]
    w, h = tin["to"][0] - tin["from"][0], tin["to"][1] - tin["from"][1]
    t = box("TinOnSide", (9.6, 1.4, 10.4), (9.6 + h, 1.4 + w, 10.4 + 2.2), "dp-tinred", faces=["north", "south", "up", "down"])
    lid = box("TinOnSideEnd", (9.6 + h, 1.4, 10.4), (9.6 + h + 0.05, 1.4 + w, 12.6), "hollow", faces=["east"])
    lid["faces"]["east"]["uv"] = [0, 0, 16, 16]
    els += turn([t, lid], [11.2, 1.4, 11.5], ry=21)
    return shape_of(tex, els, base)


def toolrack(base):
    els = drop(els_of(base), "Handle", "Spade", "Fork", "Tine", "Hoe", "Rake", "Tooth")
    # a broken handle left, leant in the corner
    stub = box("Stub", (13.6, 0, 12.4), (14.8, 10.5, 13.6), "dp-handle", rot=(0, 0, 9), origin=[14.2, 0, 13])
    for f in stub["faces"].values():
        f["uv"] = [0, 0, 1.2, 10.5]
    els.append(stub)
    return shape_of(tex_plus(base), els, base)


def snackshelf(base):
    by = named(base)
    els = drop(els_of(base), "Pack")

    def lying(src, name, x, y, z, ry):
        """A packet fallen on its back: its print faces up."""
        s = by[src]
        w = s["to"][0] - s["from"][0]
        hgt = s["to"][1] - s["from"][1]
        e = box(name, (x, y, z), (x + w, y + 0.7, z + hgt), "snackpacks", faces=["up", "north", "east", "west"])
        e["faces"]["up"]["uv"] = s["faces"]["north"]["uv"]
        e["faces"]["north"]["uv"] = s["faces"]["up"]["uv"]
        e["faces"]["east"]["uv"] = e["faces"]["west"]["uv"] = [s["faces"]["east"]["uv"][0], 8, s["faces"]["east"]["uv"][2], 9]
        return turn([e], [x + w / 2, y, z + hgt / 2], ry=ry)
    els += lying("Pack1_20", "Crushed1", 9.6, 9.5, 9.6, 23)
    els += lying("Pack0_8", "Crushed0", 3.0, 2.5, 9.4, -14)
    stand = shift(by["Pack3_42"], dx=-9.0)
    els.append(stand)  # one left standing at the top, pushed to the back
    return shape_of(tex_plus(base), els, base)


def backpack(base):
    by = named(base)
    els = []
    for k in ("StrapL", "StrapR"):  # the straps slack against the slumped back
        e = by[k]
        e["to"][1] = 5.2
        els += turn([e], [8, 0, 11], rx=8)
    tex = tex_plus(base, hollow=HOLLOW)
    # slumped: lower, a little spread, its mouth open and dark
    bag = box("Bag", (3.8, 0, 4.8), (12.2, 5.6, 11.2), "canvas")
    for f, (w, h) in (("north", (8, 5.6)), ("south", (8, 5.6)), ("east", (6, 5.6)), ("west", (6, 5.6)), ("down", (8, 6))):
        bag["faces"][f]["uv"] = [0, 0, w, h]
    bag["faces"]["up"]["uv"] = [0, 0, 8, 6]
    els.append(bag)
    els.append(hole_up("Mouth", 4.6, 5.6, 11.4, 10.4, 5.6))
    els += [box("Collar" + s, frm, to, "canvas", rot=(rx, 0, rz), origin=org) for s, frm, to, rx, rz, org in (
        ("N", (4.2, 5.6, 5.0), (11.8, 7.0, 5.5), -18, 0, [8, 5.6, 5.0]),
        ("W", (4.0, 5.6, 5.5), (4.5, 6.6, 10.8), 0, 14, [4.0, 5.6, 8]),
        ("E", (11.5, 5.6, 5.5), (12.0, 6.6, 10.8), 0, -14, [12.0, 5.6, 8]))]
    # the flap thrown forward over the front, lying open on the floor
    flap = box("Flap", (4, 0, 0.6), (12, 0.6, 4.8), "canvas", up="canvas")
    flap["faces"]["up"]["uv"] = [0, 0, 8, 4.2]
    els.append(flap)
    els.append(box("FlapFold", (4, 0, 4.4), (12, 2.4, 4.9), "canvas", rot=(-24, 0, 0), origin=[8, 0, 4.8]))
    # the pocket torn and hanging open
    pk = by["Pocket"]
    els += turn([shift(pk, dy=-0.6)], [8, 0.4, 4.8], rx=-28)
    els.append(box("Tear", (12.21, 1.2, 6.5), (12.26, 3.6, 8.2), "hollow", faces=["east"]))
    els[-1]["faces"]["east"]["uv"] = [0, 0, 16, 16]
    return shape_of(tex, els, base)


def toybox(base):
    by = named(base)
    tex = tex_plus(base, inside=WOODIN)
    els = open_box("Box", (2, 0, 4), (14, 8, 12), 0.6, "wood", "inside",
                   out_by={"north": ("toybox", [0, 0, 12, 8]), "south": ("toybox", [0, 0, 12, 8])})
    els += turn([by["Lid"]], [8, 8, 12.4], rx=100)
    return shape_of(tex, els, base)


def seedsacks(base):
    by = named(base)
    tex = tex_plus(base, hollow=HOLLOW)
    els = []
    # a sack slit at the top and slumped where it stood
    s1 = box("Sack1", (0.8, 0, 1.8), (8.2, 4.2, 8.2), "burlap")
    els += [s1, hole_up("Slit1", 2.2, 3.4, 6.8, 6.6, 4.2)]
    els += [box("Lip1" + k, frm, to, "burlap", rot=(rx, 0, rz), origin=o) for k, frm, to, rx, rz, o in (
        ("N", (2.0, 4.2, 3.2), (7.0, 5.4, 3.6), -26, 0, [4.5, 4.2, 3.2]),
        ("S", (2.0, 4.2, 6.6), (7.0, 5.0, 7.0), 30, 0, [4.5, 4.2, 7.0]))]
    # one emptied and lying flat
    els += turn([box("Sack2", (8.6, 0, 2.6), (15.2, 1.1, 10.0), "burlap")], [11.9, 0, 6.3], ry=12)
    # one tipped over, its slit mouth to the front, shaken out
    s3 = box("Sack3", (3.0, 0, 9.0), (10.0, 5.2, 15.0), "burlap")
    mouth = box("Mouth3", (3.5, 0.6, 8.94), (9.5, 4.6, 9.0), "hollow", faces=["north"])
    mouth["faces"]["north"]["uv"] = [0, 0, 16, 16]
    els += turn([s3, mouth], [6.5, 0, 12], ry=-9)
    els.append(box("Tie", (10.4, 0, 11.6), (12.4, 0.5, 13.2), "string"))
    return shape_of(tex, els, base)


def suitcase(base):
    by = named(base)
    tex = tex_plus(base, lining="backrooms:block/level5/velvet")
    L = "suitcaseleather"
    # laid flat and opened: the bottom half on the floor, the lid stood up behind on its hinge
    els = open_box("Base", (2, 0, 4), (14, 3.0, 12.4), 0.5, L, "lining")
    lid = open_box("Lid", (2, 3.0, 4), (14, 5.6, 12.4), 0.5, L, "lining", flip=True)
    els += turn(lid, [8, 3.0, 12.4], rx=95)
    els += [shift(by["ClaspL"], dy=-5.6), shift(by["ClaspR"], dy=-5.6)]
    els.append(box("Handle", (0.9, 0.8, 6.4), (2.0, 2.2, 10.0), "bakelite"))
    return shape_of(tex, els, base)


# ---------------------------------------------------------------- blocktypes, lang, run

MATERIALS = None


def materials_for(prop):
    global MATERIALS
    if MATERIALS is None:
        MATERIALS = gs.load_json("config", "searchables.json")
    t = MATERIALS
    entry = next((p for p in t["props"] if p["block"] == prop), None)
    assert entry is not None, prop
    if "materials" in entry:
        mats = entry["materials"]
    else:
        mats = t["materials"] + entry.get("extraMaterials", [])
    return [m if ":" in m else "backrooms:" + m for m in mats]


def material_rows(rows, mats):
    def full(c):
        return c if ":" in c else "backrooms:" + c
    return [d for d in rows if any(fnmatch.fnmatchcase(full(d["code"]), m) for m in mats)]


def make_blocktype(orig, code, shapes, prop, comment, rel, boxes=None):
    """The original with its code, shape bases (old base -> new base) and drops changed."""
    t = copy.deepcopy(orig)
    t["code"] = code

    def swap(s):
        if isinstance(s, dict) and "base" in s:
            assert s["base"] in shapes, s["base"]
            s["base"] = shapes[s["base"]]
    if "shape" in t:
        swap(t["shape"])
    for k in ("shapeByType", "shapebytype"):
        for v in t.get(k, {}).values():
            swap(v)
    mats = materials_for(prop)
    if "dropsByType" in t:
        by = {k: material_rows(v, mats) for k, v in t["dropsByType"].items()}
        del t["dropsByType"]
        if any(by.values()):
            t["dropsByType"] = by
        else:
            t["drops"] = []
    else:
        t["drops"] = material_rows(t.get("drops", []), mats)
    if "drops" in t and "dropsByType" in t:
        del t["drops"]
    for k, v in (boxes or {}).items():
        # in the place of the original's box of the same kind (plain or by type)
        kind = k.lower().replace("bytype", "")
        old = [o for o in t if o.lower().replace("bytype", "") == kind]
        t = {(k if o == old[0] else o): (v if o == old[0] else ov) for o, ov in t.items() if o not in old[1:]} if old else dict(t, **{k: v})
    write_json(t, rel, comment)


def sel_side(x1, y1, z1, x2, y2, z2):
    return {"selectionboxByType": boxes_by_side({"x1": x1, "y1": y1, "z1": z1, "x2": x2, "y2": y2, "z2": z2})}


# (prop, blocktype dir, original file, new code, {old shape base: (new shape base, builder)}, extra boxes, what,
#  lang anchor -> [(key, en, es)])
JOBS = [
    ("seachest", "detail", "seachest", "seachestopen",
     {"block/detail/seachest-twilight": ("block/detail/seachestopen-twilight", seachest_twilight),
      "block/detail/seachest-midnight": ("block/detail/seachestopen-midnight", seachest_midnight)},
     None, "The sea chest and the strongbox opened and emptied."),
    ("wreckcrate", "detail", "wreckcrate", "wreckcrateopen",
     {"block/detail/wreckcrate": ("block/detail/wreckcrateopen", wreckcrate)}, None, "The waterlogged crate pried open and empty."),
    ("desk", "level4", "desk", "deskbare", {"block/desk": ("block/deskbare", desk)}, sel_side(0, 0, -0.07, 1, 0.8, 0.875),
     "The office desk gone through: a drawer out, another dumped on the floor."),
    ("filingcabinet", "level4", "filingcabinet", "filingcabinetbare",
     {"block/filingcabinet": ("block/filingcabinetbare", filingcabinet)}, sel_side(0.125, 0, -0.21, 0.875, 1, 0.875),
     "The filing cabinet with its drawers run out on bare rails."),
    ("wardrobe", "level5", "wardrobe", "wardrobebare", {"block/wardrobe": ("block/wardrobebare", wardrobe)}, None,
     "The wardrobe with both doors open on a bare rail."),
    ("nightstand", "level5", "nightstand", "nightstandbare", {"block/nightstand": ("block/nightstandbare", nightstand)},
     sel_side(0.125, 0, -0.08, 0.875, 0.65, 0.875), "The nightstand with its drawer pulled out and empty."),
    ("machinecabinet", "level2", "machinecabinet", "machinecabinetbare",
     {"block/machinecabinet": ("block/machinecabinetbare", machinecabinet)}, None, "The machine cabinet with its hatch dropped open on cut wires."),
    ("machinecabinetfeed", "level2", "machinecabinetfeed", "machinecabinetfeedbare",
     {"block/machinecabinet-feed": ("block/machinecabinetfeedbare", machinecabinet)}, None,
     "The machine cabinet (feed pipe) with its hatch dropped open on cut wires."),
    ("writingdesk", "detail", "writingdesk", "writingdeskbare",
     {"block/detail/writingdesk": ("block/detail/writingdeskbare", writingdesk)}, sel_side(0, 0, 0.08, 1, 0.82, 1),
     "The writing desk with its drawers out, the paper and ink gone."),
    ("receptiondesk", "detail", "receptiondesk", "receptiondeskbare",
     {"block/detail/receptiondesk": ("block/detail/receptiondeskbare", receptiondesk)}, None,
     "The reception desk gone through: the ledger gone, its drawers out."),
    ("officebookshelf", "detail", "officebookshelf", "officebookshelfbare",
     {"block/detail/officebookshelf": ("block/detail/officebookshelfbare", officebookshelf)}, None, "The office bookshelf cleared."),
    ("hotelbookshelf", "detail", "hotelbookshelf", "hotelbookshelfbare",
     {"block/detail/hotelbookshelf": ("block/detail/hotelbookshelfbare", hotelbookshelf)}, None,
     "The hotel bookshelf with most of its books gone."),
    ("medcabinet", "detail", "medcabinet", "medcabinetbare",
     {"block/detail/medcabinet": ("block/detail/medcabinetbare", medcabinet)}, sel_side(0.0, 0, 0.0, 1.0, 1.5, 0.94),
     "The medical cabinet with every door open on bare shelves."),
    ("clothesrack", "detail", "clothesrack", "clothesrackbare",
     {"block/detail/clothesrack": ("block/detail/clothesrackbare", clothesrack)}, None, "The clothes rack with only empty hangers."),
    ("dresser", "detail", "dresser", "dresserbare", {"block/detail/dresser": ("block/detail/dresserbare", dresser)},
     sel_side(0.06, 0, 0.0, 0.94, 0.94, 0.94), "The dresser with its drawers pulled out and empty."),
    ("toolbox", "detail", "toolbox", "toolboxopen", {"block/detail/toolbox": ("block/detail/toolboxopen", toolbox)},
     sel_side(0.18, 0, 0.27, 0.82, 0.72, 0.92), "The toolbox with its lid up and nothing inside."),
    ("toolshelf", "detail", "toolshelf", "toolshelfbare", {"block/detail/toolshelf": ("block/detail/toolshelfbare", toolshelf)},
     None, "The tool shelf with its tools gone."),
    ("toolrack", "detail", "toolrack", "toolrackbare", {"block/detail/toolrack": ("block/detail/toolrackbare", toolrack)},
     None, "The tool rack with its tools gone."),
    ("snackshelf", "detail", "snackshelf", "snackshelfbare",
     {"block/detail/snackshelf": ("block/detail/snackshelfbare", snackshelf)}, None, "The snack shelf picked clean."),
    ("backpack", "detail", "backpack", "backpackopen", {"block/detail/backpack": ("block/detail/backpackopen", backpack)},
     sel_side(0.22, 0, 0.03, 0.78, 0.45, 0.76), "The lost backpack torn open and turned out."),
    ("toybox", "detail", "toybox", "toyboxopen", {"block/detail/toybox": ("block/detail/toyboxopen", toybox)},
     sel_side(0.12, 0, 0.25, 0.88, 1.06, 0.98), "The toy box with its lid up and nothing inside."),
    ("seedsacks", "detail", "seedsacks", "seedsacksopen", {"block/detail/seedsacks": ("block/detail/seedsacksopen", seedsacks)},
     {"collisionbox": {"x1": 0.04, "y1": 0, "z1": 0.1, "x2": 0.96, "y2": 0.35, "z2": 0.96},
      "selectionbox": {"x1": 0.04, "y1": 0, "z1": 0.1, "x2": 0.96, "y2": 0.35, "z2": 0.96}}, "The seed sacks slit and shaken out."),
    ("suitcase", "detail", "suitcase", "suitcaseopen", {"block/detail/suitcase": ("block/detail/suitcaseopen", suitcase)},
     {"collisionboxByType": boxes_by_side({"x1": 0.12, "y1": 0, "z1": 0.25, "x2": 0.88, "y2": 0.2, "z2": 0.78}),
      "selectionboxByType": boxes_by_side({"x1": 0.06, "y1": 0, "z1": 0.25, "x2": 0.88, "y2": 0.72, "z2": 0.92})},
     "The suitcase laid open and emptied."),
]

# lang: anchor (the original's name key) -> the new keys, English, Spanish (the same in es-419 and es-es)
LANG = [
    ("block-seachest-twilight-*", [
        ("block-seachestopen-twilight-*", "Emptied Sea Chest", "Cofre Marino Vaciado"),
        ("blockdesc-seachestopen-twilight-*", "The lid stands open on a wet, empty hold. Whatever it kept dry is gone.",
         "La tapa está abierta sobre un fondo húmedo y vacío. Lo que guardaba seco ya no está.")]),
    ("block-seachest-midnight-*", [
        ("block-seachestopen-midnight-*", "Forced Strongbox", "Caja Fuerte Forzada"),
        ("blockdesc-seachestopen-midnight-*", "The lid is forced back on a dark, empty inside. Someone got here first, and had the time.",
         "La tapa está forzada hacia atrás sobre un interior oscuro y vacío. Alguien llegó antes, y tuvo tiempo.")]),
    ("block-wreckcrate", [
        ("block-wreckcrateopen", "Pried-Open Crate", "Caja Anegada Abierta"),
        ("blockdesc-wreckcrateopen", "The lid boards are pried up and the hold is empty but for the stains of seawater.",
         "Las tablas de la tapa están arrancadas y por dentro no queda más que manchas de agua de mar.")]),
    ("block-desk-*", [
        ("block-deskbare-*", "Ransacked Desk", "Escritorio Saqueado"),
        ("blockdesc-deskbare-*", "A drawer out, another dumped on the floor, the papers gone. Only the monitor was left; nobody wanted to carry it.",
         "Un cajón fuera, otro tirado en el suelo, los papeles desaparecidos. Solo quedó el monitor: nadie quiso llevárselo.")]),
    ("block-filingcabinet-*", [
        ("block-filingcabinetbare-*", "Emptied Filing Cabinet", "Archivero Vaciado"),
        ("blockdesc-filingcabinetbare-*", "The drawers stand open on bare rails. Every file is gone.",
         "Los cajones están abiertos sobre rieles desnudos. No queda ni un expediente.")]),
    ("block-nightstand-*", [
        ("block-nightstandbare-*", "Emptied Nightstand", "Buró Vaciado"),
        ("blockdesc-nightstandbare-*", "The drawer is pulled out and empty. The lamp, for what it is worth, still works.",
         "El cajón está sacado y vacío. La lámpara, para lo que sirve, todavía funciona.")]),
    ("block-wardrobe-*", [
        ("block-wardrobebare-*", "Emptied Wardrobe", "Armario Vaciado"),
        ("blockdesc-wardrobebare-*", "Both doors hang open on a bare rail and a single hanger.",
         "Las dos puertas cuelgan abiertas sobre una barra desnuda y una sola percha.")]),
    ("block-machinecabinet-*", [
        ("block-machinecabinetbare-*", "Stripped Machine Cabinet", "Gabinete de Máquina Desvalijado"),
        ("blockdesc-machinecabinetbare-*", "The service hatch hangs open on cut wires. Anything worth having inside was pulled out.",
         "La tapa de servicio cuelga abierta sobre cables cortados. Se llevaron todo lo que valía algo.")]),
    ("block-machinecabinetfeed-*", [
        ("block-machinecabinetfeedbare-*", "Stripped Machine Cabinet", "Gabinete de Máquina Desvalijado"),
        ("blockdesc-machinecabinetfeedbare-*", "The service hatch hangs open on cut wires. Anything worth having inside was pulled out.",
         "La tapa de servicio cuelga abierta sobre cables cortados. Se llevaron todo lo que valía algo.")]),
    ("block-writingdesk-*", [
        ("block-writingdeskbare-*", "Ransacked Writing Desk", "Escritorio de Escritura Saqueado"),
        ("blockdesc-writingdeskbare-*", "The drawers stand open and the paper and ink are gone. They left the lamp.",
         "Los cajones están abiertos y el papel y la tinta ya no están. Dejaron la lámpara.")]),
    ("block-receptiondesk-*", [
        ("block-receptiondeskbare-*", "Ransacked Reception Desk", "Escritorio de Recepción Saqueado"),
        ("blockdesc-receptiondeskbare-*", "The ledger is gone and the drawers behind the counter are out, one dropped on the floor.",
         "El libro de registro ya no está y los cajones tras el mostrador están fuera, uno tirado en el suelo.")]),
    ("block-officebookshelf-*", [
        ("block-officebookshelfbare-*", "Emptied Bookshelf", "Librero Vaciado"),
        ("blockdesc-officebookshelfbare-*", "Cleared off. One binder left, fallen on its side.",
         "Lo vaciaron. Queda una carpeta, caída de lado.")]),
    ("block-hotelbookshelf-*", [
        ("block-hotelbookshelfbare-*", "Emptied Bookshelf", "Librero Vaciado"),
        ("blockdesc-hotelbookshelfbare-*", "Most of the books are gone. The few left have fallen over.",
         "Se llevaron casi todos los libros. Los pocos que quedan se han caído.")]),
    ("block-medcabinet-*", [
        ("block-medcabinetbare-*", "Emptied Medical Cabinet", "Gabinete Médico Vaciado"),
        ("blockdesc-medcabinetbare-*", "Every door hangs open on bare shelves. Not a bandage left.",
         "Todas las puertas cuelgan abiertas sobre estantes desnudos. No queda ni una venda.")]),
    ("block-clothesrack-*", [
        ("block-clothesrackbare-*", "Bare Clothes Rack", "Perchero de Ropa Vacío"),
        ("blockdesc-clothesrackbare-*", "Nothing left on it but empty hangers.", "No queda nada más que perchas vacías.")]),
    ("block-dresser-*", [
        ("block-dresserbare-*", "Emptied Dresser", "Cómoda Vaciada"),
        ("blockdesc-dresserbare-*", "The drawers are pulled out and there is nothing in them.",
         "Los cajones están sacados y no hay nada en ellos.")]),
    ("block-toolbox-*", [
        ("block-toolboxopen-*", "Emptied Toolbox", "Caja de Herramientas Vaciada"),
        ("blockdesc-toolboxopen-*", "The lid is up and the box is empty. Someone needed tools more than you.",
         "La tapa está levantada y la caja vacía. Alguien necesitaba herramientas más que tú.")]),
    ("block-toolshelf-*", [
        ("block-toolshelfbare-*", "Bare Tool Shelf", "Estante de Herramientas Vacío"),
        ("blockdesc-toolshelfbare-*", "The pegboard is bare. A tin on its side and an empty box are all that is left.",
         "El tablero perforado está desnudo. Una lata tumbada y una caja vacía es todo lo que queda.")]),
    ("block-toolrack-*", [
        ("block-toolrackbare-*", "Bare Tool Rack", "Rack de Herramientas Vacío"),
        ("blockdesc-toolrackbare-*", "Empty straps where the tools hung, and a broken handle nobody wanted.",
         "Correas vacías donde colgaban las herramientas, y un mango roto que nadie quiso.")]),
    ("block-snackshelf-*", [
        ("block-snackshelfbare-*", "Emptied Snack Shelf", "Estante de Botanas Vaciado"),
        ("blockdesc-snackshelfbare-*", "Picked clean. A few crushed packets, already empty.",
         "Lo dejaron limpio. Unos pocos paquetes aplastados, ya vacíos.")]),
    ("block-backpack-*", [
        ("block-backpackopen-*", "Emptied Backpack", "Mochila Vaciada"),
        ("blockdesc-backpackopen-*", "Torn open and turned out. Nothing left in it.",
         "Rasgada y vaciada. No queda nada dentro.")]),
    ("block-toybox-*", [
        ("block-toyboxopen-*", "Emptied Toy Box", "Caja de Juguetes Vaciada"),
        ("blockdesc-toyboxopen-*", "The lid is up and the box is empty.", "La tapa está levantada y la caja vacía.")]),
    ("block-seedsacks", [
        ("block-seedsacksopen", "Slit Seed Sacks", "Sacos de Semillas Rajados"),
        ("blockdesc-seedsacksopen", "Slit open and shaken out. Not a seed left.", "Rajados y sacudidos. No queda ni una semilla.")]),
    ("block-suitcase-*", [
        ("block-suitcaseopen-*", "Emptied Suitcase", "Maleta Vaciada"),
        ("blockdesc-suitcaseopen-*", "Laid open and turned out. Only the lining is left.",
         "Abierta y vaciada. Solo queda el forro.")]),
]


def merge_lang():
    """Each new key pair goes directly after the original's own name key (any earlier copy of a new key is removed first,
    so a re-run leaves the files as they were). The files keep their line ends and BOM."""
    for fname, col in (("en.json", 1), ("es-419.json", 2), ("es-es.json", 2)):
        path = os.path.join(ASSETS, "lang", fname)
        with open(path, encoding="utf-8", newline="") as f:
            text = f.read()
        eol = "\r\n" if "\r\n" in text else "\n"
        lines = text.split(eol)
        ours = {k for _, keys in LANG for k, *_ in keys}
        lines = [ln for ln in lines if not any(ln.startswith('\t"%s":' % k) for k in ours)]
        for anchor, keys in LANG:
            at = [i for i, ln in enumerate(lines) if ln.startswith('\t"%s":' % anchor)]
            assert len(at) == 1, (fname, anchor, at)
            new = ['\t"%s": %s,' % (k, json.dumps(v[col - 1], ensure_ascii=False)) for k, *v in keys]
            lines[at[0] + 1:at[0] + 1] = new
        out = eol.join(lines)
        if out != text:
            with open(path, "w", encoding="utf-8", newline="") as f:
                f.write(out)
            print("merged lang/" + fname)


def main():
    save_png(hollow_texture(), ("block", "detail", "emptied-hollow.png"))
    save_png(mahogany_inside_texture(), ("block", "level5", "mahogany-inside.png"))
    save_png(wetwood_inside_texture(), ("block", "detail", "wetwood-inside.png"))
    for prop, bdir, bfile, code, shapes, boxes, what in JOBS:
        orig = gs.load_json("blocktypes", bdir, bfile + ".json")
        mapping = {}
        for old, (new, build) in shapes.items():
            base = gs.load_json("shapes", *(old + ".json").split("/"))
            shape = build(base)
            write_json(shape, ("shapes",) + tuple((new + ".json").split("/")), None)
            mapping[old] = new
        make_blocktype(orig, code, mapping, prop, "Generated by tools/gen_emptied_a.py. " + what,
                       ("blocktypes", bdir, code + ".json"), boxes)
    merge_lang()


if __name__ == "__main__":
    main()
