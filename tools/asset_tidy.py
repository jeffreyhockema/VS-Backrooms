"""Leaves the assets as committed after any asset generator has run.

0.707.5 dropped 167 textures nothing names and kept one file of each set of byte-identical textures (tools/texcheck.py
fails on either), and later work gave furniture the dismantle behaviour (tools/salvage.py). The generators still draw the
dropped textures under their old names and write the blocks without the behaviour. bash tools/locked.sh run
python tools/gen_x.py calls this afterwards (`python tools/asset_tidy.py gen_x.py`), which

  - points every reference to a copy at the file that was kept (asset_tidy.json "alias"),
  - deletes the copies and the unused textures,
  - gives the furniture its dismantle behaviour (salvage.apply_files),
  - puts back the committed bytes of a texture drawn again with the same pixels (keep_same_pngs: the committed PNGs went
    through another encoder, so the same picture saved by Pillow is a few hundred bytes larger).

It changes nothing when the files are already as wanted, so a re-run of a generator leaves the tree clean.

A few generators read another one's textures from disk (round 3 of Level 15 reads gen_15's deco-band): DELAY names the
generator after which such a texture goes, so a family run in its documented order (docs/DEVELOPING.md) works. Run on its
own, an earlier generator of such a family leaves the texture behind (git status shows it) until the later one has run.
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "assets", "backrooms")
TEXTURES = os.path.join(ASSETS, "textures")
# the folders whose json files can name a texture
JSON_FOLDERS = ("blocktypes", "shapes", "itemtypes", "entities", "config")

# texture -> the generator after which it may go (a later generator of the family reads it)
DELAY = {
    "block/15/deco-band": "gen_15_r3.py",
    # Level 31: the plates round 4 draws its tubes from
    "block/31/plate-bigtv20": "gen_31_round4.py",
    "block/31/plate-name40": "gen_31_round4.py",
    "block/31/r4-tube-name40": "gen_31_round4.py",
}


def load():
    with open(os.path.join(HERE, "asset_tidy.json"), encoding="utf-8") as f:
        return json.load(f)


def resolve(path):
    """The texture file to read when a generator reads `path` (an absolute .png under textures/): the file itself, or, once
    it has been dropped as a copy, the file that was kept in its place."""
    if os.path.exists(path):
        return path
    rel = os.path.relpath(path, TEXTURES).replace("\\", "/")
    if rel.endswith(".png") and rel[:-4] in load()["alias"]:
        return os.path.join(TEXTURES, *load()["alias"][rel[:-4]].split("/")) + ".png"
    return path


def keep_same_pngs():
    """A texture a generator drew again with the same pixels but other bytes (the committed files went through a
    different PNG encoder) goes back to the committed bytes."""
    import io
    import subprocess
    from PIL import Image
    repo = os.path.normpath(os.path.join(HERE, ".."))
    try:
        out = subprocess.run(["git", "diff", "--name-only", "-z", "--", "assets/backrooms/textures"], cwd=repo, capture_output=True).stdout
    except OSError:
        return
    for rel in filter(None, out.decode("utf-8").split("\0")):
        if not rel.endswith(".png"):
            continue
        old = subprocess.run(["git", "show", "HEAD:" + rel], cwd=repo, capture_output=True)
        if old.returncode != 0:
            continue
        try:
            a = Image.open(io.BytesIO(old.stdout)).convert("RGBA")
            b = Image.open(os.path.join(repo, rel)).convert("RGBA")
        except OSError:
            continue
        if a.size == b.size and a.tobytes() == b.tobytes():
            subprocess.run(["git", "checkout", "--", rel], cwd=repo, capture_output=True)


def tidy(script=None):
    data = load()
    alias, unused = data["alias"], data["unused"]
    script = os.path.basename(script) if script else None
    # a reference is "backrooms:block/x", "block/x" or a path ending in .png: the name between a quote, colon or slash and a quote or dot
    pattern = re.compile(r'(?<=["])((?:backrooms:)?(?:textures/)?)(' + "|".join(re.escape(n) for n in alias) + r')(?=["]|\.png")')
    for sub in JSON_FOLDERS:
        base = os.path.join(ASSETS, sub)
        for dp, _, fs in os.walk(base):
            for f in fs:
                if not f.endswith(".json"):
                    continue
                path = os.path.join(dp, f)
                with open(path, encoding="utf-8", newline="") as fh:
                    text = fh.read()
                new = pattern.sub(lambda m: m.group(1) + alias[m.group(2)], text)
                if new != text:
                    with open(path, "w", encoding="utf-8", newline="") as fh:
                        fh.write(new)
    for name in list(alias) + unused:
        if name in DELAY and script != DELAY[name]:
            continue
        p = os.path.join(TEXTURES, *name.split("/")) + ".png"
        if os.path.exists(p):
            os.remove(p)
    sys.path.insert(0, HERE)
    import salvage
    salvage.apply_files()
    keep_same_pngs()


if __name__ == "__main__":
    tidy(sys.argv[1] if len(sys.argv) > 1 else None)
