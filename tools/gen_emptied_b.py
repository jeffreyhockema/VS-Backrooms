"""Emptied looks (set b) for props that can be searched: what each looks like once someone has been through it.

Run under the asset lock: bash tools/locked.sh run python tools/gen_emptied_b.py   (re-runnable and deterministic;
reads the original blocktypes and shapes, writes only new files, and merges its lang lines into en.json, es-419.json
and es-es.json, each directly after the original block's own name)

    dumpster           -> dumpsteropen-{side}             (one lid thrown back, the bin empty but for a torn bag)
    wheeliebin         -> wheeliebinopen-{side}           (the lid flipped back, the bin empty)
    trashbags          -> trashbagstorn                   (torn open, slumped, a few scraps spilled)
    trashcan           -> trashcanopen                    (the lid off and leaning on it, the can empty)
    wastebasket        -> wastebasketbare                 (tipped on its side, two balls of paper rolled out)
    mailbox            -> mailboxopen-{side}              (the door down, the inside dark, the flag down)
    postbox            -> postboxopen-{side}              (the collection door forced down, one letter left on it)
    newsbox            -> newsboxopen-{side}              (the window door pried open, the rack bare)
    roomservicetray    -> roomservicetraybare-{side}      (the cloche and the coffee gone, crumbs, the rose laid down)
    servicetrolley     -> servicetrolleybare-{side}       (the cloche lifted off onto the shelf, the plate bare, the bottle over)
    brokenvending      -> brokenvendingbare-{side}        (every coil bare, one flattened wrapper)
    vendingpile        -> vendingpilebare-{kind}-{side}   (every row bare)
    consoletable       -> consoletablebare-{side}         (the drawer pulled out and empty, the vase on its side)
    candelabra         -> candelabrabare                  (the candles gone, one burnt stub, unlit)
    candlestubs        -> candlestubsbare                 (only the wax they stood in, unlit)
    stove              -> stoveopen-{side}                (the oven door down on a dark oven, a burner grate gone)
    fryer              -> fryerbare-{side}                (the oil drained, a basket gone, the cabinet open)
    laundry            -> laundryopen-{kind}-{side}       (the porthole door open on an empty drum)
    basement-bar       -> basement-barbare-{half}-{part}-{side}   (the shelves and the counter cleared, a bottle left lying)
    basement-junk      -> basement-junkbare-{kind}-{side} (a clean mark in the dust; the jar knocked over; the rope's cut end)
    basement-winerack  -> basement-winerackbare-{part}-{side}     (the bottles gone, cobwebs, one bottle overlooked)
    fun-gift           -> fun-giftopen-{colour}-{size}    (unwrapped: the lid thrown aside, the ribbon cut, the box empty)
    fun-caketins       -> fun-caketinsbare-{side}         (the tins scraped clean to the crumbs, one turned over)
    fun-magazinetable  -> fun-magazinetablebare           (one dog-eared magazine left, a page on the floor)

Each new blocktype is the original with its code and shapes changed and its drops cut to the rows that are materials
(config/searchables.json's default list: what a searched prop still breaks into); everything else (variants, boxes,
behaviours, class, sounds, creative tabs) is copied. The candles' light and flames go with the candles.
"""
import copy
import fnmatch
import json
import os
import random

from PIL import Image

import gen_stripped as gs
from gen_stripped import box, r

ASSETS = gs.ASSETS
SHAPES = os.path.join(ASSETS, "shapes")
LANGS = ("en", "es-419", "es-es")


# ---------------------------------------------------------------- the materials (what an emptied block still drops)


def material_patterns():
    with open(os.path.join(ASSETS, "config", "searchables.json"), encoding="utf-8") as f:
        table = json.load(f)
    return [m if ":" in m else "backrooms:" + m for m in table["materials"]]


MATERIALS = material_patterns()


def is_material(code):
    full = code if ":" in code else "backrooms:" + code
    return any(fnmatch.fnmatchcase(full, p) for p in MATERIALS)


def material_drops(rows):
    return [copy.deepcopy(d) for d in rows if is_material(d["code"])]


# ---------------------------------------------------------------- shape helpers


def load_shape(base):
    with open(os.path.join(SHAPES, *base.split("/")) + ".json", encoding="utf-8") as f:
        return json.load(f)


def named(base, name):
    for e in base["elements"]:
        if e["name"] == name:
            return copy.deepcopy(e)
    raise KeyError(name)


def drop(els, *prefixes):
    return [copy.deepcopy(e) for e in els if not e["name"].startswith(prefixes)]


def pick(els, *prefixes):
    return [copy.deepcopy(e) for e in els if e["name"].startswith(prefixes)]


def turn(e, origin, rx=0, ry=0, rz=0):
    """The element turned about `origin` (it must not be turned already)."""
    assert not any(e.get(k) for k in ("rotationX", "rotationY", "rotationZ")), e["name"]
    e["rotationOrigin"] = [r(v) for v in origin]
    for k, v in (("rotationX", rx), ("rotationY", ry), ("rotationZ", rz)):
        if v:
            e[k] = v
    return e


def move(e, dx=0, dy=0, dz=0):
    e["from"] = [r(e["from"][0] + dx), r(e["from"][1] + dy), r(e["from"][2] + dz)]
    e["to"] = [r(e["to"][0] + dx), r(e["to"][1] + dy), r(e["to"][2] + dz)]
    if "rotationOrigin" in e:
        o = e["rotationOrigin"]
        e["rotationOrigin"] = [r(o[0] + dx), r(o[1] + dy), r(o[2] + dz)]
    return e


def faces_only(e, keep):
    e["faces"] = {k: v for k, v in e["faces"].items() if k in keep}
    return e


def retex(e, key):
    for f in e["faces"].values():
        f["texture"] = "#" + key
    return e


def backed(e, tex=None):
    """A door's back face (the originals have none: nobody saw them from behind)."""
    if "south" not in e["faces"]:
        f = copy.deepcopy(e["faces"]["north"])
        if tex:
            f["texture"] = "#" + tex
        e["faces"]["south"] = f
    return e


def plate(name, frm, to, tex, face, uv=None):
    """A one-face sheet (a dark opening, a mark on the floor)."""
    e = box(name, frm, to, tex, faces=[face])
    if uv:
        e["faces"][face]["uv"] = uv
    return e


def shell(prefix, frm, to, t, out, inside, floor=True, outer_uv=None, top=None):
    """An open-topped box: four walls t thick (outside `out`, inside `inside`) and a floor whose top is `inside`.
    outer_uv: {face: uv} for the outer faces (the original solid's own, so the outside looks as it did)."""
    (x1, y1, z1), (x2, y2, z2) = frm, to
    yb = y1 + t if floor else y1
    els = []
    if floor:
        els.append(box(prefix + "Floor", (x1, y1, z1), (x2, yb, z2), out, up=inside))
    els += [
        box(prefix + "WallN", (x1, yb, z1), (x2, y2, z1 + t), out, sides={"north": out, "south": inside, "east": out, "west": out}),
        box(prefix + "WallS", (x1, yb, z2 - t), (x2, y2, z2), out, sides={"north": inside, "south": out, "east": out, "west": out}),
        box(prefix + "WallW", (x1, yb, z1 + t), (x1 + t, y2, z2 - t), out, sides={"east": inside, "west": out, "north": out, "south": out}),
        box(prefix + "WallE", (x2 - t, yb, z1 + t), (x2, y2, z2 - t), out, sides={"west": inside, "east": out, "north": out, "south": out}),
    ]
    if top:
        for e in els[-4:]:
            e["faces"]["up"]["texture"] = "#" + top
    if outer_uv:
        for e in els:
            for f, uv in outer_uv.items():
                fc = e["faces"].get(f)
                if fc and fc["texture"] == "#" + out and f in ("north", "south", "east", "west"):
                    fc["uv"] = list(uv)
    return els


def shape_of(base, tex_add, els):
    tex = dict(base["textures"])
    tex.update(tex_add)
    return gs.keep_only_used(gs.shape_file(tex, els, base))


def bits(prefix, tex, n, area, size, seed, y=0.0, h=0.12):
    """n little flat scraps (crumbs, paper bits) scattered over area (x1, z1, x2, z2), each turned a little."""
    rng = random.Random(seed)
    out = []
    for i in range(n):
        s = rng.uniform(size * 0.6, size)
        x = rng.uniform(area[0], area[2] - s)
        z = rng.uniform(area[1], area[3] - s)
        e = box("%s%d" % (prefix, i), (x, y, z), (x + s, y + h, z + s * rng.uniform(0.6, 1.0)), tex)
        e["faces"]["up"]["uv"] = [0, 0, r(min(16, s * 2)), r(min(16, s * 2))]
        out.append(turn(e, ((x + x + s) / 2, y, z + s / 2), ry=rng.choice((-35, -20, 15, 30, 40))))
    return out


# ---------------------------------------------------------------- textures


def trashbag_torn_texture():
    """trashbag-torn: the black bin-bag plastic split open: ragged tears, their edges stretched pale, the dark inside
    showing through. 32 x 32 like trashbag."""
    img = Image.open(gs.tex_path("block/detail/trashbag")).convert("RGBA")
    px = img.load()
    rng = random.Random(7301)
    S = img.width
    for (cx, cy, ln, ang) in ((9, 8, 14, 0.5), (22, 20, 16, -0.7), (6, 25, 9, 0.2), (24, 6, 8, 1.2)):
        dx, dy = __import__("math").cos(ang), __import__("math").sin(ang)
        for t in range(-ln // 2, ln // 2 + 1):
            w = max(0, int(2.4 - abs(t) / (ln / 4.5)))  # the tear opens widest in its middle
            for o in range(-w - 1, w + 2):
                x = int(round(cx + dx * t - dy * (o + rng.uniform(-0.4, 0.4))))
                y = int(round(cy + dy * t + dx * (o + rng.uniform(-0.4, 0.4))))
                if not (0 <= x < S and 0 <= y < S):
                    continue
                if abs(o) <= w - 1:  # the hole: the dark inside
                    k = rng.uniform(0.8, 1.1)
                    px[x, y] = (int(8 * k), int(8 * k), int(9 * k), 255)
                else:  # the stretched, whitened edge of the plastic
                    v = rng.randint(70, 104)
                    px[x, y] = (v, v, v + 4, 255)
    return img


def newsfront_empty_texture():
    """newsfront-empty: the newspaper box's front with nothing behind its window: the papers gone, the dark inside, a
    bare wire rack, a scrap of newsprint caught on it. The frame, coin slot and paint are newsfront's own."""
    img = Image.open(gs.tex_path("block/detail/newsfront")).convert("RGBA")
    px = img.load()
    rng = random.Random(7302)
    for y in range(3, 19):
        for x in range(3, 29):
            k = rng.uniform(0.85, 1.15)
            px[x, y] = (int(16 * k), int(19 * k), int(27 * k), 255)
    for x in range(4, 28):  # the rack's wires
        px[x, 14] = (96, 98, 104, 255)
        px[x, 9] = (78, 80, 86, 255)
    for y in range(9, 18):
        for x in (8, 23):
            px[x, y] = (86, 88, 94, 255)
    for (x, y) in ((11, 13), (12, 13), (13, 13), (12, 12), (11, 15), (12, 15)):  # a torn corner of newsprint on the wire
        px[x, y] = (196, 190, 170, 255)
    return img


def dustmark_texture():
    """junk-dustmark: the shape a thing kept clean in the Basement's dust, seen from above: a ring of grey dust, thick at
    the edge and thinning inward, the middle bare (cut out). 32 x 32."""
    S = 32
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = img.load()
    rng = random.Random(7303)
    for y in range(S):
        for x in range(S):
            d = min(x, y, S - 1 - x, S - 1 - y)  # how far in from the edge
            p = 0.95 if d < 3 else 0.55 if d < 5 else 0.12 if d < 8 else 0.0
            if rng.random() < p:
                v = rng.randint(96, 124)
                px[x, y] = (v, v - 4, v - 12, 255)
    return img


# ---------------------------------------------------------------- the shapes


def dumpster(base):
    body = named(base, "Body")
    uv = {f: v["uv"] for f, v in body["faces"].items()}
    els = shell("", (-6, 1, 1), (22, 18, 15), 1, "binsgreen", "metaldark", outer_uv=uv)
    for e in els:
        if e["name"] == "Floor":
            e["faces"]["down"]["uv"] = uv["down"]
    els += pick(base["elements"], "Wheel", "Lip")
    # the lip is a solid frame plate: open its middle so the inside shows (four rails round the mouth)
    els = [e for e in els if e["name"] != "Lip"]
    lip = named(base, "Lip")
    (x1, y1, z1), (x2, y2, z2) = lip["from"], lip["to"]
    for nm, a, b in (("LipN", (x1, y1, z1), (x2, y2, z1 + 1.5)), ("LipS", (x1, y1, z2 - 1.5), (x2, y2, z2)),
                     ("LipW", (x1, y1, z1 + 1.5), (x1 + 1.5, y2, z2 - 1.5)), ("LipE", (x2 - 1.5, y1, z1 + 1.5), (x2, y2, z2 - 1.5))):
        els.append(box(nm, a, b, "metaldark"))
    # the two lids: the left one thrown back over its hinge, the right one still down (as the one lid was, tilted)
    lid = named(base, "Lid")
    left = copy.deepcopy(lid)
    left["name"], left["to"] = "LidOpen", [8, lid["to"][1], lid["to"][2]]
    left.pop("rotationX")
    turn(left, (8, 18.75, 15.2), rx=86)
    right = copy.deepcopy(lid)
    right["name"], right["from"] = "LidShut", [8, lid["from"][1], lid["from"][2]]
    for e, w in ((left, 14.5), (right, 14.5)):
        for f in ("north", "south", "up", "down"):
            u = e["faces"][f]["uv"]
            e["faces"][f]["uv"] = [0, u[1], r(16 * w / 29), u[3]]
    # what is left: a slit bag slumped against the back and a scrap of paper
    els += [left, right,
            turn(box("Bag", (-4.5, 2, 8.6), (3.5, 13, 14), "trashbagtorn", up="trashbagtorn"), (-0.5, 2, 11.3), ry=8),
            turn(box("Scrap", (4, 2, 3.5), (7.5, 2.15, 6.5), "paper", faces=["up"]), (5.75, 2, 5), ry=-24)]
    return shape_of(base, {"trashbagtorn": "backrooms:block/detail/trashbag-torn", "paper": "backrooms:block/detail/paper"}, els)


def wheeliebin(base):
    body = named(base, "Body")
    uv = {f: v["uv"] for f, v in body["faces"].items()}
    els = shell("", (3, 1, 3), (13, 15, 13), 0.8, "binplastic", "inside", outer_uv=uv)
    els += pick(base["elements"], "Wheel")
    lid = turn(named(base, "Lid"), (8, 15.5, 13.6), rx=96)  # thrown up and back on its hinge
    els.append(lid)
    els.append(turn(box("Scrap", (5, 1.8, 6), (8.5, 1.95, 9.5), "paper", faces=["up"]), (6.75, 1.8, 7.75), ry=31))
    return shape_of(base, {"inside": "backrooms:block/props/metal-dark", "paper": "backrooms:block/detail/paper"}, els)


def trashbags(base):
    T = "torn"
    els = [
        turn(box("Bag1", (1, 0, 2), (8.5, 3.2, 9.5), "trashbag", up=T), (4.75, 0, 5.75), ry=9),
        box("Bag2", (8, 0, 4), (15, 4.4, 12), "trashbag", up=T),
        turn(box("Bag3", (2.5, 0, 9.5), (9, 1.8, 15.5), "trashbag", up=T), (5.75, 0, 12.5), ry=-14),
    ]
    # Bag2's mouth split and the plastic folded out, as the cardboard box's flaps
    els += [
        turn(box("FlapN", (8.4, 4.4, 1.8), (14.6, 4.6, 4), T, faces=["up", "down"]), (8, 4.4, 4), rx=-30),
        turn(box("FlapE", (15, 4.4, 4.6), (17.2, 4.6, 11.4), T, faces=["up", "down"]), (15, 4.4, 8), rz=-38),
        turn(box("Tie", (10.6, 0, 12.6), (12.4, 0.6, 13.4), "trashbag"), (11.5, 0, 13), ry=40),
    ]
    els += bits("Scrap", "paper", 4, (1, 9, 8, 15.5), 2.6, 7311, y=1.8, h=0.1)[:2]
    els += bits("Spill", "paper", 3, (8.5, 12.2, 15, 15.5), 2.4, 7312, y=0, h=0.1)
    return shape_of(base, {T: "backrooms:block/detail/trashbag-torn", "paper": "backrooms:block/detail/paper"}, els)


def trashcan(base):
    G = "trashgrey"
    body = named(base, "Body")
    uv = {f: v["uv"] for f, v in body["faces"].items()}
    els = shell("", (4, 0, 4), (12, 12, 12), 0.6, G, "inside", outer_uv=uv)
    # the rim, a ring now that the lid is off
    els += [box("RimN", (3.5, 11.5, 3.5), (12.5, 12.5, 4.3), G), box("RimS", (3.5, 11.5, 11.7), (12.5, 12.5, 12.5), G),
            box("RimW", (3.5, 11.5, 4.3), (4.3, 12.5, 11.7), G), box("RimE", (11.7, 11.5, 4.3), (12.5, 12.5, 11.7), G)]
    # the lid on its edge on the floor, leaning on the can's west side
    lid = named(base, "Lid")
    lid["from"], lid["to"] = [2.4, 0, 4.5], [3.4, 7, 11.5]
    for f, (w, h) in (("north", (1, 7)), ("south", (1, 7)), ("up", (1, 7)), ("down", (1, 7)), ("east", (7, 7)), ("west", (7, 7))):
        lid["faces"][f]["uv"] = [0, 0, w, h]
    els.append(turn(lid, (2.4, 0, 8), rz=-10))
    els += bits("Ball", "paper", 1, (12.6, 12.6, 14.6, 14.6), 1.6, 7313, y=0, h=1.4)
    return shape_of(base, {"inside": "backrooms:block/detail/steeldark", "paper": "backrooms:block/detail/paper"}, els)


def wastebasket(base):
    # on its side, its mouth to the west, the two balls of paper rolled out of it
    walls = pick(base["elements"], "Wall", "Floor")
    els = [turn(e, (8, 3, 8), rz=90) for e in walls]
    els += [move(named(base, "Ball1"), dx=-3.4, dy=-0.5, dz=0.4), move(named(base, "Ball2"), dx=-6.6, dy=-0.5, dz=2.6)]
    return shape_of(base, {}, els)


def mailbox(base):
    door = ("DoorLow", "DoorA1", "DoorA2", "DoorA3", "Latch", "Number")
    els = drop(base["elements"], *door, "FlagArm", "FlagTip")
    # the dark inside where the door was
    D, z = "dark", 3.96
    els += [plate("InLow", (5.3, 12.9, z), (10.7, 15, z + 0.02), D, "north"),
            plate("InA1", (5.3, 15, z), (10.7, 15.9, z + 0.02), D, "north"),
            plate("InA2", (5.9, 15.9, z), (10.1, 16.7, z + 0.02), D, "north"),
            plate("InA3", (7.1, 16.7, z), (8.9, 17.2, z + 0.02), D, "north")]
    # the door, dropped open on its hinge
    for nm in door:
        els.append(turn(backed(named(base, nm)), (8, 13.0, 3.6), rx=-100))
    # the flag down, along the box
    for nm in ("FlagArm", "FlagTip"):
        els.append(turn(named(base, nm), (11.85, 14.4, 9.2), rx=90))
    return shape_of(base, {D: "backrooms:block/detail/snackvendinside"}, els)


def postbox(base):
    door = ("Door", "Hinge", "TimesPlate", "PullBar", "PullPost0", "PullPost1", "LockPlate")
    els = drop(base["elements"], *door)
    els = [e for e in els if e["name"] != "DoorRim"] + [named(base, "DoorRim")]
    els.append(plate("Inside", (4.5, 4.7, 3.44), (11.5, 9.1, 3.48), "dark", "north"))
    for nm in door:
        e = named(base, nm)
        if nm == "Hinge":
            els.append(e)
            continue
        els.append(turn(backed(e, "dark") if nm == "Door" else e, (8, 4.6, 3.2), rx=-92))
    # one letter left lying on the open door
    els.append(turn(box("Letter", (6.2, 4.95, -0.9), (9.8, 5.05, 1.5), "paper"), (8, 4.95, 0.3), ry=12))
    return shape_of(base, {"dark": "backrooms:block/detail/snackvendinside", "paper": "backrooms:block/detail/paper"}, els)


def newsbox(base):
    els = drop(base["elements"], "Front")
    front = named(base, "Front")
    front["faces"]["north"]["texture"] = "#emptyfront"
    els.append(front)
    # the window door, pried open and hanging forward on its bottom hinge
    x1, x2, y1, y2, f = 3.9, 12.1, 11.7, 18.7, 0.8
    door = [box("DoorB", (x1, y1, 3.5), (x2, y1 + f, 3.9), "postblue"), box("DoorT", (x1, y2 - f, 3.5), (x2, y2, 3.9), "postblue"),
            box("DoorW", (x1, y1 + f, 3.5), (x1 + f, y2 - f, 3.9), "postblue"), box("DoorE", (x2 - f, y1 + f, 3.5), (x2, y2 - f, 3.9), "postblue"),
            box("DoorGlass", (x1 + f, y1 + f, 3.65), (x2 - f, y2 - f, 3.75), "glass", faces=["north", "south"])]
    door[-1]["faces"]["north"]["uv"] = door[-1]["faces"]["south"]["uv"] = [0, 0, 16, 16]
    els += [turn(e, (8, 11.7, 3.9), rx=-42) for e in door]
    return shape_of(base, {"emptyfront": "backrooms:block/detail/newsfront-empty", "glass": "backrooms:block/detail/brokenvglass"}, els)


def roomservicetray(base):
    gone = ("Dome", "CKnob", "Coffee", "Stem", "Leaf", "Bloom", "SpoonBowl", "SpoonHandle")
    els = drop(base["elements"], *gone)
    # the rose, pulled from the vase and dropped on the cloth
    els += [turn(box("RoseStem", (4.4, 0.9, 10.2), (8.6, 1.3, 10.6), "l5stem"), (6.5, 0.9, 10.4), ry=-14),
            turn(box("RoseBloom", (3.6, 0.9, 9.8), (4.7, 1.9, 10.9), "l5rose"), (6.5, 0.9, 10.4), ry=-14)]
    # crumbs on the bare plate, the spoon dropped in the cup's saucer
    els += bits("Crumb", "crumb", 5, (4.6, 6.4, 8.4, 9.6), 0.45, 7321, y=1.1, h=0.12)
    els += [turn(box("Spoon", (9.6, 1.1, 10.0), (11.8, 1.3, 10.35), "l5silver"), (10.7, 1.1, 10.2), ry=28)]
    return shape_of(base, {"crumb": "backrooms:block/detail/l5coffee"}, els)


def servicetrolley(base):
    els = drop(base["elements"], "Cloche", "Knob", "Bottle")
    # the cloche lifted off and set upside down on the lower shelf, its knob under it
    cl = named(base, "Cloche")
    cl["from"], cl["to"] = [4, 3.3, 5.5], [10, 5.8, 11.5]
    els.append(turn(cl, (7, 4.15, 8.5), rx=180, ry=0))
    els.append(box("ClocheKnob", (6.5, 2.5, 8), (7.5, 3.3, 9), "silver"))
    # the bottle knocked over on the cloth, crumbs on the bare plate
    b = box("Bottle", (2.5, 12, 9.5), (7.5, 13.5, 11), "bankergreen")
    els.append(turn(b, (5, 12, 10.25), ry=-22))
    els += bits("Crumb", "crumb", 4, (11.7, 3.2, 13.8, 5.3), 0.45, 7322, y=12.3, h=0.12)
    return shape_of(base, {"crumb": "backrooms:block/detail/l5coffee"}, els)


def brokenvending(base):
    els = drop(base["elements"], "Packets", "Fallen")
    f = named(base, "Fallen1")  # one wrapper left in the tray, flattened and empty
    f["name"], f["to"] = "Wrapper", [f["to"][0], r(f["from"][1] + 0.25), f["to"][2]]
    els.append(f)
    return shape_of(base, {}, els)


def vendingpile(base):
    els = [e for e in base["elements"] if not any(fc.get("texture") == "#snackvendrows" for fc in e["faces"].values())]
    return shape_of(base, {}, els)


def consoletable(base):
    els = drop(base["elements"], "Vase", "Flowers")
    D, IN = "mahogany", "inside"
    # the drawer pulled out of the apron's front and empty
    els.append(plate("Mouth", (4.4, 10.3, 9.47), (11.6, 11.8, 9.49), IN, "north"))
    dz = 5.4
    els += [box("DrawerFront", (4.2, 10.15, dz), (11.8, 11.95, dz + 0.6), D),
            box("DrawerBottom", (4.6, 10.3, dz + 0.6), (11.4, 10.55, 10.2), D, up=IN),
            box("DrawerW", (4.6, 10.55, dz + 0.6), (4.95, 11.6, 10.2), D, sides={"east": IN}),
            box("DrawerE", (11.05, 10.55, dz + 0.6), (11.4, 11.6, 10.2), D, sides={"west": IN}),
            box("DrawerKnob", (7.6, 10.8, dz - 0.5), (8.4, 11.3, dz), "brass")]
    # the vase knocked over on the marble, the dried flowers spilled out of it
    v = box("Vase", (9, 13, 11.3), (13.4, 15.4, 13.7), "vase")
    v["faces"]["west"]["texture"] = "#" + IN
    els.append(turn(v, (11.1, 13, 12.5), ry=-16))
    els += [turn(box("Spill", (5.6, 13, 11.2), (8.6, 13.7, 13.4), "driedflowers"), (7.1, 13, 12.3), ry=-24)]
    return shape_of(base, {IN: "backrooms:block/detail/cabinetbare-inside"}, els)


def candelabra(base):
    els = drop(base["elements"], "Candle", "Wax")
    # the candles gone; their drips left on the pans, and one burnt-down stub, unlit
    els += [box("DripL", (2.6, 14, 7.0), (4.3, 14.25, 8.9), "wax"),
            box("DripR", (11.8, 14, 7.2), (13.4, 14.25, 8.6), "wax"),
            box("Stub", (7.5, 15, 7.5), (8.5, 16.1, 8.5), "tubewarm"),
            box("StubWax", (8.1, 15, 7.3), (8.7, 15.8, 7.6), "wax"),
            box("Wick", (7.9, 16.1, 7.9), (8.1, 16.4, 8.1), "wick")]
    return shape_of(base, {"wick": "backrooms:block/detail/blackmetal"}, els)


def candlestubs(base):
    els = pick(base["elements"], "Plate", "Puddle", "Pool")
    # the wax rings left where each stood, a burnt wick in one
    els.append(turn(box("Wick", (9.4, 0.75, 8.0), (10.4, 0.9, 8.25), "blackmetal"), (9.9, 0.75, 8.1), ry=35))
    return shape_of(base, {}, els)


def stove(base):
    door = ("Door", "Window", "HandleBar", "HandlePost0", "HandlePost1")
    els = drop(base["elements"], *door, "Grate1")
    els.append(plate("Oven", (1.6, 2.6, 2.44), (14.4, 9.65, 2.48), "dark", "north"))
    els.append(box("Rack", (1.6, 5.6, 2.3), (14.4, 5.8, 2.44), "snackchrome", faces=["north", "up"]))
    for nm in door:
        e = named(base, nm)
        els.append(turn(backed(e, "stovesteel") if nm == "Door" else e, (8, 2.5, 2.0), rx=-84))
    # one burner grate gone: its burner bare
    els.append(box("Burner1", (10, 13.25, 10), (14.5, 13.3, 13.5), "metaldark", faces=["up"]))
    return shape_of(base, {"dark": "backrooms:block/detail/snackvendinside"}, els)


def fryer(base):
    els = drop(base["elements"], "Oil", "Basket1", "Door", "HandleBar", "HandlePost")
    # the oil drained: the vat dark and dry, a crust at the bottom
    els.append(box("Vat", (3, 11.25, 4), (13, 11.3, 13.5), "dark", faces=["up"]))
    els += bits("Crust", "crust", 4, (3.5, 4.5, 12.5, 13), 1.4, 7331, y=11.3, h=0.08)
    # the cabinet under it open (the oil drained out through it), dark inside
    els.append(plate("Cabinet", (2.1, 2.1, 2.44), (13.9, 9.4, 2.48), "dark", "north"))
    for nm in ("Door", "HandleBar", "HandlePost0", "HandlePost1"):
        e = named(base, nm)
        els.append(turn(backed(e, "stovesteel") if nm == "Door" else e, (2, 2, 2.5), ry=104))
    return shape_of(base, {"dark": "backrooms:block/detail/snackvendinside", "crust": "backrooms:block/detail/fryeroil"}, els)


def laundry(base):
    els = list(base["elements"])
    # the porthole door swung open on its hinge (its left, seen from in front): a cross of two plates cut
    # from the front's own ring and glass, so it reads round
    hx = 11.9
    for nm, (x1, x2, y1, y2) in (("DoorWide", (4.5, 11.3, 4.2, 8.9)), ("DoorTall", (5.6, 10.2, 2.9, 10.2))):
        e = box(nm, (x1, y1, 1.3), (x2, y2, 2.0), "fridgewhite", sides={"north": "washerfront", "south": "washerfront"})
        u1, u2 = (15 - x2) * 16 / 14, (15 - x1) * 16 / 14
        v1, v2 = (15 - y2) * 16 / 15, (15 - y1) * 16 / 15
        e["faces"]["north"]["uv"] = [r(u1), r(v1), r(u2), r(v2)]
        e["faces"]["south"]["uv"] = [r(u2), r(v1), r(u1), r(v2)]
        els.append(turn(e, (hx, 6, 2.0), ry=-112))
    # the drum behind the glass, dark (the porthole's glass is the front's own; this darkens what is seen through it)
    return shape_of(base, {}, els)


def bar(part):
    def build(base):
        els = list(base["elements"])
        if part == "l-lower":
            els = drop(els, "Bottle", "BottleNeck", "Glass")
            g = box("Glass", (8.6, 15.5, 7.4), (10.6, 16.9, 8.8), "glass-green", sides={"west": "dark"})
            els.append(turn(g, (9.6, 15.5, 8.1), ry=-30))
            els.append(box("Ring", (5.1, 15.5, 9.1), (6.5, 15.53, 10.5), "glass-amber", faces=["up"]))
            tex = {"dark": "backrooms:block/basement/bakelite"}
        elif part == "r-lower":
            els = drop(els, "Siphon")
            els.append(box("Cap", (10.6, 15.5, 11.4), (11.2, 15.8, 12.0), "chrome"))
            tex = {}
        elif part == "l-upper":
            els = drop(els, "Bot", "Neck", "Tumbler")
            # one bottle left lying on the lower shelf, its neck out
            els += [box("Lying", (8.2, 3.9, 12.9), (11.6, 5.5, 14.5), "glass-amber"),
                    box("LyingNeck", (6.9, 4.3, 13.3), (8.2, 5.1, 14.1), "glass-amber")]
            tex = {}
        else:
            els = drop(els, "Bot", "Neck", "Tumbler")
            t = box("Tumbler", (4.5, 8.9, 13.2), (6.3, 10.3, 14.6), "glass-green")  # on its side
            els.append(turn(t, (5.4, 8.9, 13.9), ry=20))
            tex = {}
        return shape_of(base, tex, els)
    return build


def junk(kind):
    def build(base):
        tex = {"dust": "backrooms:block/basement/junk-dustmark"}
        if kind == "rope":
            # the coil gone: the cut end of it, frayed, and its mark in the dust
            tail = named(base, "Tail")
            els = [tail, box("Mark", (3.2, 0.01, 3.2), (12.8, 0.05, 12.8), "dust", faces=["up"])]
            els.append(turn(box("Frayed", (9.6, 0, 9.8), (11.2, 0.6, 10.6), "rope"), (11, 0, 12), ry=22.5))
        elif kind == "crowbar":
            m = box("Mark", (6.6, 0.01, 0.8), (9.4, 0.05, 15.2), "dust", faces=["up"])
            els = [turn(m, (8, 0, 8), ry=22.5)]
        elif kind == "bottle":
            m = box("Mark", (5.6, 0.01, 3.2), (10.4, 0.05, 14.8), "dust", faces=["up"])
            els = [turn(m, (8, 0, 8), ry=-22.5)]
        else:
            # the jar knocked over, its lid off beside it and what was in it gone
            jar = box("Jar", (5.0, 0, 5.0), (10.0, 5, 11.0), "jar", sides={"north": "mouth"})  # on its side, mouth north
            els = [box("Mark", (5.3, 0.01, 5.3), (10.7, 0.05, 10.7), "dust", faces=["up"]),
                   turn(jar, (7.5, 0, 8), ry=-18),
                   turn(box("Lid", (10.2, 0, 3.0), (15.0, 0.8, 7.8), "lid"), (12.6, 0, 5.4), ry=24)]
            tex["mouth"] = "backrooms:block/detail/snackvendinside"
        return shape_of(base, tex, els)
    return build


def winerack(part):
    def build(base):
        els = drop(base["elements"], "Bottle", "Shoulder", "Neck", "Dust")
        if part == "lower":
            els += pick(base["elements"], "Bottle00", "Shoulder00", "Neck00")
        # cobwebs across two bare cubbies, where the bottles kept them off
        for i, (x1, x2, y) in enumerate(((5.75, 10, 1.0 if part == "lower" else 0.5), (10.75, 14.5, 11.5 if part == "lower" else 11.0))):
            w = box("Web%d" % i, (x1, y, 9), (x2, y + 4.5, 9.05), "cobweb", faces=["north", "south"])
            w["faces"]["north"]["uv"] = [0, 0, 8, 8]
            w["faces"]["south"]["uv"] = [0, 0, 8, 8]
            els.append(turn(w, ((x1 + x2) / 2, y, 9), ry=35 if i else -35))
        return shape_of(base, {}, els)
    return build


def gift(base):
    wrap = next(k for k in base["textures"] if k.startswith("giftwrap"))
    rib = next(k for k in base["textures"] if k.startswith("ribbon"))
    bx, lid = named(base, "Box"), named(base, "Lid")
    (x1, _, z1), (x2, h, z2) = bx["from"], bx["to"]
    # the box open and empty, cardboard inside
    els = shell("", (x1, 0, z1), (x2, h, z2), 0.4, wrap, "card")
    # the lid thrown off, upside down on the floor and leaning on the box's west side
    lw = lid["to"][0] - lid["from"][0]
    lid["from"], lid["to"] = [r(x1 - 2.2), 0, lid["from"][2]], [r(x1 - 0.2), r(lw), lid["to"][2]]
    for f in ("north", "south"):
        lid["faces"][f]["uv"] = [0, 0, 2, r(lw)]
    for f in ("up", "down"):
        lid["faces"][f]["uv"] = [0, 0, 2, r(lw)]
    lid["faces"]["east"]["texture"] = "#card"
    els.append(turn(lid, (x1 - 0.2, 0, 8), rz=-14))
    # the ribbon cut and dropped: two lengths on the floor, the bow beside them
    els += [turn(box("RibbonA", (x2 + 0.2, 0, 2), (x2 + 1.6, 0.12, 14), rib), (x2 + 0.9, 0, 8), ry=-8),
            turn(box("RibbonB", (4, 0, z2 + 0.4), (13, 0.12, z2 + 1.8), rib), (8.5, 0, z2 + 1.1), ry=6)]
    for nm in ("LoopA", "LoopB", "Knot"):
        e = named(base, nm)
        dy = -e["from"][1]
        move(e, dx=4.6, dy=dy, dz=-5.6)
        els.append(e)
    return shape_of(base, {"card": "backrooms:block/supplybox-torn-inside"}, els)


def caketins(base):
    els = drop(base["elements"], "Sponge", "Tin")
    for i in range(3):
        t = named(base, "Tin%d" % i)
        (x1, y1, z1), (x2, y2, z2) = t["from"], t["to"]
        if i == 2:  # turned over, scraped clean
            t["faces"]["up"] = {"texture": "#caketin", "uv": [0, 0, r(x2 - x1), r(z2 - z1)]}
            els.append(turn(t, ((x1 + x2) / 2, (y1 + y2) / 2, (z1 + z2) / 2), rx=180))
            continue
        els += shell("Tin%d" % i, (x1, y1, z1), (x2, y2, z2), 0.3, "caketin", "caketin")
    els += bits("Crumb", "velvet", 3, (1.9, 6.1, 5.3, 9.9), 0.6, 7341, y=5.3, h=0.18)
    els += bits("CrumbB", "velvet", 2, (6.3, 6.1, 9.7, 9.9), 0.5, 7342, y=5.3, h=0.18)
    return shape_of(base, {}, els)


def magazinetable(base):
    els = drop(base["elements"], "Mag2", "Mag3", "Mag1")
    m = box("Mag1", (5, 6, 4.5), (9, 6.3, 10), "magazines")
    els.append(turn(m, (7, 6, 7.25), ry=38))
    els.append(turn(box("Page", (9.5, 0, 9.5), (12.5, 0.06, 13.5), "magazines", faces=["up"]), (11, 0, 11.5), ry=-28))
    return shape_of(base, {}, els)


# ---------------------------------------------------------------- the blocktypes


def make_blocktype(orig, code, shape_map, rel, what, tweak=None):
    """The original with its code, shapes and drops changed (drops: its material rows only)."""
    t = copy.deepcopy(orig)
    t["code"] = code

    def swap(s):
        if isinstance(s, dict) and "base" in s:
            s["base"] = shape_map[s["base"]]
    if "shape" in t:
        swap(t["shape"])
    for k in ("shapeByType", "shapebytype"):
        for v in t.get(k, {}).values():
            swap(v)
    if "drops" in t:
        t["drops"] = material_drops(t["drops"])
    if "dropsByType" in t:
        t["dropsByType"] = {k: material_drops(v) for k, v in t["dropsByType"].items()}
    if tweak:
        tweak(t)
    gs.write_json(t, rel, "Generated by tools/gen_emptied_b.py. " + what)


def unlit(t):
    """The candles are gone: no light, no flames."""
    for k in ("lightHsv", "lightHsvByType", "particleProperties"):
        t.pop(k, None)


def reach_front(z1):
    """A drawer or a door now stands out in front: the selection box reaches it (collision stays the original's)."""
    def tweak(t):
        for e in t.get("selectionboxByType", {}).values():
            e["z1"] = z1
    return tweak


# (blocktype rel, new code, what, {original shape base: builder}, tweak, lang)
FAMILIES = [
    ("detail/dumpster", "dumpsteropen", "The dumpster with one lid thrown back and nothing worth having left in it.",
     {"block/detail/dumpster": dumpster}, None),
    ("detail/wheeliebin", "wheeliebinopen", "The wheelie bin with its lid flipped back, empty.", {"block/detail/wheeliebin": wheeliebin}, None),
    ("detail/trashbags", "trashbagstorn", "The bags of rubbish torn open and picked through.", {"block/detail/trashbags": trashbags}, None),
    ("detail/trashcan", "trashcanopen", "The trash can with its lid off, empty.", {"block/detail/trashcan": trashcan}, None),
    ("detail/wastebasket", "wastebasketbare", "The wastebasket tipped over and gone through.", {"block/detail/wastebasket": wastebasket}, None),
    ("detail/mailbox", "mailboxopen", "The mailbox with its door down and its flag down, empty.", {"block/detail/mailbox": mailbox}, None),
    ("detail/postbox", "postboxopen", "The street mailbox with its collection door forced open.", {"block/detail/postbox": postbox}, None),
    ("detail/newsbox", "newsboxopen", "The newspaper box pried open, its rack bare.", {"block/detail/newsbox": newsbox}, None),
    ("detail/roomservicetray", "roomservicetraybare", "The room service tray with the cloche and the food gone.",
     {"block/detail/roomservicetray": roomservicetray}, None),
    ("detail/servicetrolley", "servicetrolleybare", "The room service trolley with the cloche lifted off and the plate bare.",
     {"block/detail/servicetrolley": servicetrolley}, None),
    ("detail/brokenvending", "brokenvendingbare", "The broken vending machine with every coil bare.",
     {"block/detail/brokenvending": brokenvending}, None),
    ("detail/vendingpile", "vendingpilebare", "The vending machine with every row bare.",
     {"block/detail/vendingpile-standing": vendingpile, "block/detail/vendingpile-toppled": vendingpile,
      "block/detail/vendingpile-ontop": vendingpile}, None),
    ("detail/consoletable", "consoletablebare", "The console table with its drawer pulled out and the vase knocked over.",
     {"block/detail/consoletable": consoletable}, reach_front(0.3)),
    ("detail/candelabra", "candelabrabare", "The candelabra with its candles gone, unlit.", {"block/detail/candelabra": candelabra}, unlit),
    ("detail/candlestubs", "candlestubsbare", "Where the candle stubs stood: only their wax, unlit.", {"block/detail/candlestubs": candlestubs}, unlit),
    ("detail/stove", "stoveopen", "The griddle with its oven door down on an empty oven.", {"block/detail/stove": stove}, None),
    ("detail/fryer", "fryerbare", "The deep fryer drained, its cabinet open.", {"block/detail/fryer": fryer}, None),
    ("detail/laundry", "laundryopen", "The washing machine or dryer with its door open on an empty drum.",
     {"block/detail/laundry-washer": laundry, "block/detail/laundry-dryer": laundry}, None),
    ("basement/basement-bar", "basement-barbare", "The home bar with its shelves and counter cleared of bottles.",
     {"block/basement/bar-" + p: bar(p) for p in ("l-lower", "r-lower", "l-upper", "r-upper")}, None),
    ("basement/basement-junk", "basement-junkbare", "What is left where the Basement's junk was taken.",
     {"block/basement/junk-" + k: junk(k) for k in ("rope", "crowbar", "bottle", "jar")}, None),
    ("basement/basement-winerack", "basement-winerackbare", "The wine rack with its bottles gone.",
     {"block/basement/winerack-" + p: winerack(p) for p in ("lower", "upper")}, None),
    ("fun/fun-caketins", "fun-caketinsbare", "The cooling rack with every tin scraped clean.", {"block/fun/fun-caketins": caketins}, None),
    ("fun/fun-magazinetable", "fun-magazinetablebare", "The magazine table with one magazine left.",
     {"block/fun/fun-magazinetable": magazinetable}, None),
] + [
    ("fun/fun-gift-%s-%s" % (c, s), "fun-giftopen", "A gift unwrapped and empty, its lid thrown aside.",
     {"block/fun/fun-gift-%s-%s" % (c, s): gift}, None)
    for c in ("blue", "green", "purple", "red", "yellow") for s in ("small", "tall")
]


def new_base(old, code, orig_code):
    """The emptied shape's path: the original's with the block's code changed (block/detail/vendingpile-standing ->
    block/detail/vendingpilebare-standing; block/basement/bar-l-lower -> block/basement/barbare-l-lower)."""
    folder, name = old.rsplit("/", 1)
    short_orig = orig_code.split("-", 1)[1] if orig_code.startswith(("basement-",)) else orig_code
    short_new = code.split("-", 1)[1] if code.startswith(("basement-",)) else code
    if name == short_orig or name.startswith(short_orig + "-"):
        return folder + "/" + short_new + name[len(short_orig):]
    if orig_code == "vendingpile" or orig_code == "laundry":
        return folder + "/" + code + name[len(orig_code):]
    raise ValueError((old, code))


# ---------------------------------------------------------------- lang


LANG = {  # original's name key -> [(key, en, es)]  (es-419 and es-es alike)
    "block-dumpster-*": [("block-dumpsteropen-*", "Emptied Dumpster", "Contenedor de Basura Vaciado"),
                         ("blockdesc-dumpsteropen-*", "One lid thrown back and nothing left in it worth the climb. Someone has been through it already.",
                          "Una tapa echada hacia atrás y nada dentro que valga la pena. Alguien ya lo revisó.")],
    "block-wheeliebin-*": [("block-wheeliebinopen-*", "Emptied Wheelie Bin", "Bote de Basura con Ruedas Vaciado"),
                           ("blockdesc-wheeliebinopen-*", "The lid hangs open over an empty bin.", "La tapa cuelga abierta sobre un bote vacío.")],
    "block-trashbags": [("block-trashbagstorn", "Torn Bags of Rubbish", "Bolsas de Basura Rotas"),
                        ("blockdesc-trashbagstorn", "Torn open and picked through. Whatever was worth taking has been taken.",
                         "Rasgadas y revisadas. Lo que valía la pena ya se lo llevaron.")],
    "block-trashcan": [("block-trashcanopen", "Emptied Trash Can", "Bote de Basura Vaciado"),
                       ("blockdesc-trashcanopen", "The lid is off and the can is empty.", "La tapa está en el suelo y el bote, vacío.")],
    "block-wastebasket": [("block-wastebasketbare", "Tipped Wastebasket", "Papelera Volcada"),
                          ("blockdesc-wastebasketbare", "Knocked over and gone through. Only a couple of balls of paper rolled out.",
                           "Volcada y revisada. Solo rodaron fuera un par de bolas de papel.")],
    "block-mailbox-*": [("block-mailboxopen-*", "Emptied Mailbox", "Buzón Vaciado"),
                        ("blockdesc-mailboxopen-*", "The door hangs open and the flag is down. No letters today, or any day.",
                         "La puerta cuelga abierta y la bandera está abajo. Hoy no hay cartas, ni ningún día.")],
    "block-postbox-*": [("block-postboxopen-*", "Emptied Mailbox", "Buzón Vaciado"),
                        ("blockdesc-postboxopen-*", "The collection door has been forced open. One letter was left behind.",
                         "Forzaron la puerta de recogida. Quedó una sola carta.")],
    "block-newsbox-*": [("block-newsboxopen-*", "Emptied Newspaper Box", "Buzón de Periódicos Vaciado"),
                        ("blockdesc-newsboxopen-*", "Pried open, and not one paper left in the rack.",
                         "Abierto a la fuerza, y sin un solo periódico en el estante.")],
    "block-roomservicetray-*": [("block-roomservicetraybare-*", "Emptied Room Service Tray", "Charola de Servicio a la Habitación Vacía"),
                                ("blockdesc-roomservicetraybare-*", "The cloche is gone and the plate is bare but for crumbs.",
                                 "La campana no está y el plato está vacío, salvo unas migas.")],
    "block-servicetrolley-*": [("block-servicetrolleybare-*", "Emptied Room Service Trolley", "Carrito de Servicio Vaciado"),
                               ("blockdesc-servicetrolleybare-*", "The cloche has been lifted off and the plate is bare. The bottle was knocked over.",
                                "Levantaron la campana y el plato está vacío. La botella quedó tumbada.")],
    "block-brokenvending-*": [("block-brokenvendingbare-*", "Emptied Vending Machine", "Máquina Expendedora Vaciada"),
                              ("blockdesc-brokenvendingbare-*", "Every coil is bare. Whoever smashed the glass took everything behind it.",
                               "Todas las espirales están vacías. Quien rompió el cristal se llevó todo lo que había detrás.")],
    "block-vendingpile-*": [("block-vendingpilebare-*", "Emptied Vending Machine", "Máquina Expendedora Vaciada"),
                            ("blockdesc-vendingpilebare-*", "Every row is empty.", "Todas las filas están vacías.")],
    "block-consoletable-*": [("block-consoletablebare-*", "Rummaged Console Table", "Mesa Consola Revuelta"),
                             ("blockdesc-consoletablebare-*", "The drawer is pulled out and empty, and the vase lies on its side.",
                              "El cajón está sacado y vacío, y el jarrón está tumbado.")],
    "block-candelabra": [("block-candelabrabare", "Bare Candelabra", "Candelabro sin Velas"),
                         ("blockdesc-candelabrabare", "The candles have been taken. One burnt-down stub and the drips are all that is left.",
                          "Se llevaron las velas. Solo quedan un cabo consumido y los goterones de cera.")],
    "block-candlestubs": [("block-candlestubsbare", "Wax Puddles", "Charcos de Cera"),
                          ("blockdesc-candlestubsbare", "Someone took the last of the candles. Only the wax they stood in is left.",
                           "Alguien se llevó lo último de las velas. Solo queda la cera donde estaban.")],
    "block-stove-*": [("block-stoveopen-*", "Emptied Griddle", "Plancha Vaciada"),
                      ("blockdesc-stoveopen-*", "The oven door hangs open on a cold, empty oven.", "La puerta del horno cuelga abierta sobre un horno frío y vacío.")],
    "block-fryer-*": [("block-fryerbare-*", "Drained Deep Fryer", "Freidora Vaciada"),
                      ("blockdesc-fryerbare-*", "The oil has been drained off and the cabinet under it stands open.",
                       "Escurrieron el aceite y el gabinete de abajo quedó abierto.")],
    "block-laundry-dryer-*": [("block-laundryopen-dryer-*", "Emptied Tumble Dryer", "Secadora Vaciada")],
    "block-laundry-*": [("block-laundryopen-*", "Emptied Washing Machine", "Lavadora Vaciada"),
                        ("blockdesc-laundryopen-*", "The door hangs open on an empty drum.", "La puerta cuelga abierta sobre un tambor vacío.")],
    "block-basement-bar-*": [("block-basement-barbare-*", "Emptied Home Bar", "Barra de Casa Vaciada"),
                             ("blockdesc-basement-barbare-*", "The bottles have been cleared away. One was left lying on its side.",
                              "Se llevaron las botellas. Una quedó tumbada.")],
    "block-basement-junk-rope-*": [("block-basement-junkbare-rope-*", "Frayed Rope End", "Cabo de Cuerda Deshilachado"),
                                   ("blockdesc-basement-junkbare-rope-*", "All that is left of a coil of rope: a frayed, cut end.",
                                    "Lo que queda de un rollo de cuerda: un cabo cortado y deshilachado.")],
    "block-basement-junk-crowbar-*": [("block-basement-junkbare-crowbar-*", "Mark in the Dust", "Marca en el Polvo"),
                                      ("blockdesc-basement-junkbare-crowbar-*", "A clean shape in the dust where a crowbar lay. Someone got here first.",
                                       "Una silueta limpia en el polvo donde había una palanca. Alguien llegó primero.")],
    "block-basement-junk-bottle-*": [("block-basement-junkbare-bottle-*", "Mark in the Dust", "Marca en el Polvo"),
                                     ("blockdesc-basement-junkbare-bottle-*", "A clean shape in the dust where a bottle lay. Someone got here first.",
                                      "Una silueta limpia en el polvo donde había una botella. Alguien llegó primero.")],
    "block-basement-junk-jar-*": [("block-basement-junkbare-jar-*", "Knocked-Over Jar", "Frasco Volcado"),
                                  ("blockdesc-basement-junkbare-jar-*", "Knocked over, its lid off and whatever was in it gone.",
                                   "Volcado, sin tapa, y sin lo que tuviera dentro.")],
    "block-basement-winerack-*": [("block-basement-winerackbare-*", "Emptied Wine Rack", "Botellero de Vino Vaciado"),
                                  ("blockdesc-basement-winerackbare-*", "Bare cubbies and cobwebs. Hardly a bottle was overlooked.",
                                   "Huecos vacíos y telarañas. Casi no se les pasó ninguna botella.")],
    "block-fun-gift-*": [("block-fun-giftopen-*", "Opened Gift", "Regalo Abierto"),
                         ("blockdesc-fun-giftopen-*", "Unwrapped, the lid thrown aside, and nothing inside.", "Desenvuelto, con la tapa a un lado, y nada dentro.")],
    "block-fun-caketins-*": [("block-fun-caketinsbare-*", "Empty Cooling Rack", "Rejilla de Enfriamiento Vacía"),
                             ("blockdesc-fun-caketinsbare-*", "Every tin scraped clean down to the crumbs.", "Todos los moldes raspados hasta las migas.")],
    "block-fun-magazinetable": [("block-fun-magazinetablebare", "Bare Magazine Table", "Mesa de Revistas Vacía"),
                                ("blockdesc-fun-magazinetablebare", "One dog-eared magazine left; the rest are gone.",
                                 "Queda una revista con las esquinas dobladas; las demás ya no están.")],
}


def merge_lang(lang):
    """Puts each new line directly after the original's name (replacing its value if it is there already), keeping the
    file's BOM and line endings."""
    path = os.path.join(ASSETS, "lang", lang + ".json")
    with open(path, "rb") as f:
        raw = f.read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    eol = "\r\n" if "\r\n" in text else "\n"
    lines = text.split(eol)

    def find(key):
        head = '\t"%s":' % key
        for i, ln in enumerate(lines):
            if ln.startswith(head):
                return i
        return -1
    for anchor, entries in LANG.items():
        at = find(anchor)
        if at < 0:
            raise SystemExit("%s: no %s" % (lang, anchor))
        for key, en, es in entries:
            line = '\t"%s": %s,' % (key, json.dumps(en if lang == "en" else es, ensure_ascii=False))
            i = find(key)
            if i >= 0:
                lines[i] = line
                at = i
            else:
                lines.insert(at + 1, line)
                at += 1
    out = eol.join(lines)
    data = (b"\xef\xbb\xbf" if bom else b"") + out.encode("utf-8")
    if data != raw:
        with open(path, "wb") as f:
            f.write(data)
        print("merged lang/%s.json" % lang)


# ---------------------------------------------------------------- run


def main():
    gs.save_png(trashbag_torn_texture(), ("block", "detail", "trashbag-torn.png"))
    gs.save_png(newsfront_empty_texture(), ("block", "detail", "newsfront-empty.png"))
    gs.save_png(dustmark_texture(), ("block", "basement", "junk-dustmark.png"))
    for rel, code, what, builders, tweak in FAMILIES:
        folder, name = rel.split("/")
        orig = gs.load_json("blocktypes", folder, name + ".json")
        shape_map = {}
        for old, build in builders.items():
            nb = new_base(old, code, orig["code"])
            shape_map[old] = nb
            gs.write_json(build(load_shape(old)), ("shapes",) + tuple(nb.split("/")[:-1]) + (nb.split("/")[-1] + ".json",), None)
        out_name = code + name[len(orig["code"]):] if name != orig["code"] else code
        make_blocktype(orig, code, shape_map, ("blocktypes", folder, out_name + ".json"), what, tweak)
    for lang in LANGS:
        merge_lang(lang)


if __name__ == "__main__":
    main()
