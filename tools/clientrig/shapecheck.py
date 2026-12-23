"""Refuse shapes the game client crashes on (client-only: the server never loads a shape, so no server test sees these).

    python tools/clientrig/shapecheck.py [shapes dir]        (default assets/backrooms/shapes; exit 1 when any animation is bad)

Vintage Story throws "Invalid animation ... QuantityFrames always must be higher than frame number" the first time an
animation with a keyframe at frame >= quantityframes plays, and the whole client dies. Also refused: a keyframe element
that sets only some of an offset / rotation / stretch triplet (rotationZ without rotationX/Y ...). The animator reads all
three with .Value, so it throws "Nullable object must have a value" every tick. Vanilla never does either.
Ported from the Real World mod's tools/clientrig/shapecheck.py.
"""
import json
import pathlib
import sys

try:
    import json5
except ImportError:  # shapes are plain JSON as a rule; json5 only rescues a shape with a comment in it
    json5 = None

HERE = pathlib.Path(__file__).resolve().parent
TRIPLETS = (("offsetX", "offsetY", "offsetZ"), ("rotationX", "rotationY", "rotationZ"), ("stretchX", "stretchY", "stretchZ"))


def load(p):
    text = p.read_text(encoding="utf-8-sig")
    try:
        return json.loads(text)
    except ValueError:
        if json5 is None:
            raise
        return json5.loads(text)


def check(root):
    """(problems, shapes read, shapes that did not parse)"""
    bad, read, unparsed = [], 0, []
    for p in sorted(root.rglob("*.json")):
        try:
            d = load(p)
        except Exception:  # noqa: BLE001  (not a shape, or broken JSON: the game reports that itself at load)
            unparsed.append(p.relative_to(root).as_posix())
            continue
        if not isinstance(d, dict):
            continue
        read += 1
        rel = p.relative_to(root).as_posix()
        for a in d.get("animations") or []:
            q = a.get("quantityframes", a.get("quantityFrames"))
            keys = [k for k in a.get("keyframes") or [] if isinstance(k, dict)]
            frames = [k.get("frame", 0) for k in keys]
            if q is not None and frames and max(frames) >= q:
                bad.append(f"{rel}: animation '{a.get('code')}' quantityframes={q} but a key at frame {max(frames)}")
            for k in keys:
                for el, v in (k.get("elements") or {}).items():
                    if not isinstance(v, dict):
                        continue
                    for g in TRIPLETS:
                        n = sum(1 for c in g if c in v)
                        if 0 < n < 3:
                            bad.append(f"{rel}: animation '{a.get('code')}' frame {k.get('frame', 0)} element '{el}' sets only "
                                       f"{[c for c in g if c in v]} (all three of {g[0][:-1]}X/Y/Z are needed)")
    return bad, read, unparsed


def main():
    root = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else HERE.parents[1] / "assets" / "backrooms" / "shapes"
    bad, read, unparsed = check(root)
    for b in bad[:60]:
        print("[shapecheck]", b)
    if len(bad) > 60:
        print(f"[shapecheck] ... and {len(bad) - 60} more")
    print(f"shapecheck: {read} shapes read, {len(unparsed)} did not parse, {len(bad)} problem(s)")
    for u in unparsed[:20]:  # shapes are client-only: a server boot never reads them, so this is the only check
        print("[shapecheck] %s: does not parse" % u)
    sys.exit(1 if bad or unparsed else 0)


if __name__ == "__main__":
    main()
