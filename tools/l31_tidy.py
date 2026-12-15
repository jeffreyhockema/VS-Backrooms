"""Leaves Level 31's assets as committed after any of the gen_31*.py generators has run.

0.707.5 dropped the textures nothing names and kept one file of each set of byte-identical textures
(tools/texcheck.py fails on either). The generators still draw them under their own names, so each calls tidy()
as its last step: it points every reference at the kept file, deletes the copies and the unused textures, and
gives the furniture the dismantle behaviour (salvage.apply_files, which the generators' own blocks lack).
The first four generators (gen_31, _props, _walls, _round3) only repoint references: round 4 and the content script read
their textures, so the copies go when round 4 (or any later one) has run.
It does nothing when the files are already as wanted, so a re-run leaves the tree clean.
"""
import os
import re

ASSETS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "backrooms")
TEXTURES = os.path.join(ASSETS, "textures")

# the copy's texture path -> the kept one (named by plate_shapes() in gen_31_round3.py and the round 4 tubes)
ALIASES = {
    "block/31/plate-bigtv20": "block/31/plate-bigtv10",
    "block/31/plate-name40": "block/31/plate-name00",
    "block/31/r4-tube-name40": "block/31/r4-tube-name00",
}

# drawn by the generators but named by no file since the models and newer textures replaced them
UNUSED = """
block/31/cab-bezel block/31/cab-side-barrels block/31/cab-side-pyramid block/31/cab-side-shooter block/31/case-gold
block/31/cctv-body block/31/cctv-lens block/31/chain block/31/cinema-top block/31/counter-top block/31/deck-plinth
block/31/discoball block/31/disp-body block/31/disp-btn block/31/disp-front block/31/dj-front block/31/dj-top
block/31/fountain-grille block/31/fountain-lit block/31/mat-gunmetal block/31/mat-white block/31/mixer-top
block/31/neon-cyan block/31/neon-magenta block/31/plate-exit00 block/31/plate-red block/31/r4-boot-black
block/31/r4-laces-black block/31/r4-napkin block/31/r4-slipmat block/31/r4-tread-teal block/31/r4-wheel-teal
block/31/record block/31/shelf-back block/31/shelf-wood block/31/skate-tan block/31/skate-white block/31/speaker-front
block/31/speaker-horn block/31/speaker-side block/31/speaker-woofer block/31/stall-panel block/31/truss-lens-amber
block/31/truss-lens-violet block/31/wheel-cyan block/31/wheel-green block/31/wheel-orange block/31/wheel-pink
block/31/wheel-purple block/31/wheel-yellow item/31/greencard item/31/hotdog item/31/pepperoni item/31/pizza item/31/wings
""".split()


def tidy(drop=True):
    """drop=False for the generators whose textures a later one reads (gen_31 to gen_31_round3: round 4 draws from the plates)."""
    pattern = re.compile(r'(?<=[":])(' + "|".join(re.escape(n) for n in ALIASES) + r')(?=")')
    for sub in (("blocktypes", "31"), ("shapes", "block", "31"), ("shapes", "item", "31"), ("itemtypes", "31")):
        folder = os.path.join(ASSETS, *sub)
        if not os.path.isdir(folder):
            continue
        for f in os.listdir(folder):
            if not f.endswith(".json"):
                continue
            path = os.path.join(folder, f)
            with open(path, encoding="utf-8", newline="") as fh:
                text = fh.read()
            new = pattern.sub(lambda m: ALIASES[m.group(1)], text)
            if new != text:
                with open(path, "w", encoding="utf-8", newline="") as fh:
                    fh.write(new)
    for name in (list(ALIASES) + UNUSED) if drop else []:
        p = os.path.join(TEXTURES, *name.split("/")) + ".png"
        if os.path.exists(p):
            os.remove(p)
    import salvage
    salvage.apply_files()
