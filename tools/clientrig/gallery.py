"""Gallery scenarios: every searchable prop full and emptied side by side, and every creature spawn item with what it places.

    python tools/clientrig/gallery.py <out dir>            writes <out>/searchgallery.yaml and <out>/creaturegallery.yaml
    python tools/clientrig/gallery.py <out dir> --only 1,16,41   the prop gallery for those table props only (a recheck)
    tools/clientrig/rig-locked.sh <out>/searchgallery.yaml <out>/run --mods <Mods>     (BACKROOMS_RIG_LIMIT=3600 for the long one)
    python tools/clientrig/gallery.py --sheets <run dir>   contact sheets of the shots, labelled, beside them

Both run in Level 10 by day, in creative, the HUD off. Props: /backrooms searchgallery <n> sets table prop n down 4 blocks ahead,
full on the left and emptied on the right; a shot from the front and the emptied prop from its front left and front right.
Creatures: the hotbar holding the item (its icon, cropped on the sheet), then the item used on the ground 5 blocks ahead, and a shot of what came.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))


def start():
    return [
        {"expect_no_startup_issues": ""},
        {"bot": "closeguis"}, {"bot": "hud off"}, {"bot": "wait 3000"}, {"bot": "ready 48"},
        {"cmd": "/backrooms heal"}, {"cmd": "/backrooms director off"}, {"cmd": "/gamemode creative"},
        {"server": "/time setmonth jun"}, {"server": "/time set 12:00"},
        {"cmd": "/backrooms goto 10 timeout=60"}, {"bot": "movewait"}, {"bot": "ready 48"},
        {"bot": "daylight"}, {"bot": "slot 0"}, {"bot": "look 0 0"}, {"bot": "wait 1500"},
    ]


def props():
    with open(os.path.join(REPO, "assets", "backrooms", "config", "searchables.json"), encoding="utf-8-sig") as f:
        return [p["block"] for p in json.load(f)["props"]]


def slug(text):
    return "".join(c if c.isalnum() or c == "-" else "_" for c in text.lower()).strip("_")


def search_gallery(only=None):
    st = start()
    for i, block in enumerate(props()):
        if only is not None and i not in only:
            continue
        name = "%02d-%s" % (i, slug(block))
        st += [
            {"server": "/time set 12:00"},
            {"bot": "look 0 0"},
            {"cmd": "/backrooms searchgallery %d" % i},
            {"expect_chat": "gallery %d:" % i},
            {"bot": "wait 1500"},
            {"bot": "look 0 -4"}, {"bot": "wait 500"},
            {"shot": name + "-front"},
            # the emptied prop (2 east, 4 north of the spot) from its front left and front right, 34 degrees off
            {"cmd": "/tp ~ ~ ~-1"}, {"bot": "wait 700"},
            {"bot": "look 34 -12"}, {"bot": "wait 500"},
            {"shot": name + "-left"},
            {"cmd": "/tp ~4 ~ ~"}, {"bot": "wait 700"},
            {"bot": "look 326 -12"}, {"bot": "wait 500"},
            {"shot": name + "-right"},
            {"cmd": "/tp ~-4 ~ ~1"}, {"bot": "wait 700"},
        ]
    st.append({"expect_no_log": "Unhandled exception"})
    return {"description": "Gallery: every searchable prop (config/searchables.json) full on the left and emptied on the right, from the front, and the emptied one from its front left and front right, Level 10 by day.", "steps": st}


def creatures():
    with open(os.path.join(REPO, "assets", "backrooms", "itemtypes", "creature", "creature.json"), encoding="utf-8-sig") as f:
        return json.load(f)["variantgroups"][0]["states"]


def creature_gallery():
    st = start()
    for kind in creatures():
        code = "backrooms:creature-" + kind
        st += [
            {"server": "/time set 12:00"},
            {"cmd": "/backrooms clear 64"},
            {"bot": "look 0 0"},
            {"cmd": "/backrooms rig itemshow " + code},
            {"expect_chat": "rig-itemshow"},
            # the icon: the hotbar with the item selected (creature items have no handbook page); the sheet crops the slot
            {"bot": "hud on"}, {"bot": "wait 800"}, {"shot": kind + "-icon"}, {"bot": "hud off"},
        ]
        if kind == "thething":  # only into water
            st += [{"cmd": "/backrooms rig place game:water-still-7@0,-6"}]
        st += [
            {"bot": "look 0 -17"}, {"bot": "wait 500"},
            {"bot": "use 200"}, {"bot": "wait 1200"},
            {"bot": "look 0 -12"}, {"bot": "wait 300"},
            {"shot": kind + "-placed"},
        ]
    st += [{"cmd": "/backrooms clear 64"}, {"expect_no_log": "Unhandled exception"}]
    return {"description": "Gallery: every creature spawn item, the hotbar holding it (its icon) and what it places when used on the ground 5 blocks ahead (the Thing into water), Level 10 by day, creative.", "steps": st}


def write(out, only=None):
    import yaml
    os.makedirs(out, exist_ok=True)
    jobs = [("searchgallery", search_gallery(only))] + ([("creaturegallery", creature_gallery())] if only is None else [])
    for name, scen in jobs:
        with open(os.path.join(out, name + ".yaml"), "w", encoding="utf-8") as f:
            yaml.safe_dump(scen, f, sort_keys=False, allow_unicode=True, width=1000)
        print(os.path.join(out, name + ".yaml"))


def sheets(run):
    from PIL import Image, ImageDraw
    shots = []
    for root, _, files in os.walk(run):
        shots += [os.path.join(root, f) for f in files if f.endswith(".png") and not f.startswith("sheet")]
    groups = {}
    for p in sorted(shots):
        base = os.path.basename(p)[:-4]
        key, _, view = base.rpartition("-")
        groups.setdefault(key, {})[view] = p
    w, h, per = 640, 360, 12
    keys = sorted(groups)
    for page in range(0, len(keys), per):
        chunk = keys[page:page + per]
        views = sorted({v for k in chunk for v in groups[k]})
        sheet = Image.new("RGB", (w * len(views), (h + 24) * len(chunk)), (20, 20, 20))
        d = ImageDraw.Draw(sheet)
        for r, k in enumerate(chunk):
            d.text((6, r * (h + 24) + 5), k, fill=(255, 255, 255))
            for c, v in enumerate(views):
                if v in groups[k]:
                    im = Image.open(groups[k][v]).convert("RGB")
                    if v == "icon":  # the selected hotbar slot, enlarged
                        sx, sy = im.width / 1920, im.height / 1080
                        im = im.crop((int(478 * sx), int(982 * sy), int(566 * sx), int(1070 * sy))).resize((h, h), Image.NEAREST)
                        sheet.paste(im, (c * w + (w - h) // 2, r * (h + 24) + 24))
                    else:
                        sheet.paste(im.resize((w, h)), (c * w, r * (h + 24) + 24))
        path = os.path.join(run, "sheet-%02d.jpg" % (page // per + 1))
        sheet.save(path, quality=85)
        print(path)


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "--sheets":
        sheets(sys.argv[2])
    elif len(sys.argv) == 2:
        write(sys.argv[1])
    elif len(sys.argv) == 4 and sys.argv[2] == "--only":
        write(sys.argv[1], {int(v) for v in sys.argv[3].split(",")})
    else:
        print(__doc__)
        sys.exit(2)
