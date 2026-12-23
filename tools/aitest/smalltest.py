"""Headless checks of the 2026-11 feedback round's small package (butter, borax, vanilla drinks, rot).

    python tools/aitest/smalltest.py --mods "$TEMP/backrooms-build/build-fbsmall/Mods" --port 43280 [--layout 16] [--washers 400]

Starts a dedicated server on a fresh world (layout version --layout, default the current one) and prints:
- the average drops of the icebox, washer, dryer, torn supply box and emptied crate over many rolls (`/backrooms classdrops`);
- Level 8's ore round some spots (`/backrooms smalltest ore`): borax in a version 16 world, none (vanilla's only) in a version 15 one;
  and the saltpeter crust on its caves' rock in a version 18 world, none in or over its cave band before (vanilla's lies far under it);
  and bauxite rock, ilmenite and chromite in its cave band in a version 19 world, none there before (vanilla's lie far under it);
- the water class carried between a bucket, jug and bowls and onto a bowl split off a stack (`/backrooms smalltest pour`);
- the water class kept by barrels and set-down buckets, poured into and out of (`/backrooms smalltest placed set`), and read back after a restart of the server (`placed check`);
- what sawing a full cabinet and breaking a cache pay, a stripped cabinet set down, a popper gift searched and a drink from a
  stack of filled bowls (`/backrooms smalltest fixes`);
- a bowl or jug of each vanilla liquid drunk through the game's own code by a straw dummy (`/backrooms smalltest sip`).
"""
import argparse
import os
import re
import subprocess
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import run  # noqa: E402


class LayoutServer(run.Server):
    def __init__(self, mods, data, port, layout):
        import threading
        self.lines = []
        self.lock = threading.Lock()
        self.ready = threading.Event()
        exe = self.find_server()
        # The game keeps only the world settings some mod declares (WorldConfig.loadWorldConfigValues), and the Backrooms mod
        # does not declare its layout version (it must never show in the create-world screen), so a value passed in
        # WorldConfig is dropped and the new world gets the current layout. A throwaway content mod that declares the key,
        # loaded beside the mod, lets the value through (as WorldConfiguration, the part of the config that holds settings).
        extra = ""
        mod_paths = ["--addModPath", mods.replace("\\", "/")]  # (one option with several values: repeating it fails to parse)
        if layout:
            pin = os.path.join(data, "pin-mods")
            os.makedirs(os.path.join(pin, "layoutpin"))
            with open(os.path.join(pin, "layoutpin", "modinfo.json"), "w") as f:
                f.write('{ "type": "content", "modid": "layoutpin", "name": "Layout pin", "version": "1.0.0" }')
            with open(os.path.join(pin, "layoutpin", "worldconfig.json"), "w") as f:
                f.write('{ "worldConfigAttributes": [ { "code": "backroomsLayoutVersion", "dataType": "intinput", "default": "%d" } ] }' % layout)
            mod_paths.append(pin.replace("\\", "/"))
            extra = ", WorldConfiguration: { backroomsLayoutVersion: %d }" % layout
        cfg = "{ Port: %d, WorldConfig: { Seed: '12345', WorldType: 'backrooms', PlayStyle: 'backrooms'%s } }" % (port, extra)
        self.p = subprocess.Popen([exe, "--dataPath", data] + mod_paths + ["--withconfig", cfg],
                                  stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, bufsize=0)
        threading.Thread(target=self.read, daemon=True).start()


def ask(srv, command, pattern, timeout=120):
    """Sends a command and returns the first server line after it that matches the pattern (or None)."""
    mark = srv.mark()
    srv.cmd(command)
    return srv.wait(lambda s: s if re.search(pattern, s) else None, mark, timeout)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--mods", required=True)
    ap.add_argument("--port", type=int, default=43280)
    ap.add_argument("--layout", type=int, default=0, help="layout version of the new world (passed as backroomsLayoutVersion; 0 = the build's CurrentVersion): 15 for a world without borax ore, 16 for one with; 17 for one without the saltpeter crust, 18 for one with; 18 for one without bauxite, ilmenite and chromite in Level 8's caves, 19 for one with")
    ap.add_argument("--washers", type=int, default=600)
    ap.add_argument("--skip-ore", action="store_true")
    ap.add_argument("--only-ore", action="store_true")
    ap.add_argument("--only-faceling", action="store_true")
    a = ap.parse_args()
    data = tempfile.mkdtemp(prefix="smalltest-")
    srv = LayoutServer(a.mods, data, a.port, a.layout)
    try:
        if not srv.ready.wait(600):
            print("FAIL: the server did not start")
            return 1
        time.sleep(3)
        n = a.washers
        for block in () if a.only_ore or a.only_faceling else ("icebox-north", "laundry-washer-north", "laundry-dryer-north", "supplybox-torn", "crate-open"):
            line = ask(srv, "/backrooms classdrops %s 0 0 %d" % (block, n), r"average per roll|No such block", 60)
            print((line or "no answer for " + block).split("] ", 1)[-1])
        fails = []
        if not a.skip_ore and not a.only_faceling:
            ore = None
            for _ in range(40):
                line = ask(srv, "/backrooms smalltest ore 8 4 48", r"smalltest ore: (Level|\d+ of)|Found nowhere|no such", 240)
                print((line or "no answer").split("] ", 1)[-1])
                if line and "Level 8" in line:
                    ore = line
                    break
                time.sleep(8)
            # Borax ore in Level 8 comes with layout 16 and not before
            m = re.search(r"layout version (\d+).*?borax (\d+)", ore or "")
            v = re.search(r"layout version (\d+)", ore or "")
            if not v:
                fails.append("ore: no Level 8 answer to check")
            else:
                borax = int(m.group(2)) if m else 0
                if int(v.group(1)) >= 16 and borax == 0:
                    fails.append("ore: no borax in Level 8 of a layout %s world" % v.group(1))
                elif int(v.group(1)) < 16 and borax > 0:
                    fails.append("ore: %d borax in Level 8 of a layout %s world" % (borax, v.group(1)))
                # The saltpeter crust in (and over) the cave band comes with layout 18 and not before
                crust = sum(int(c) for c in re.findall(r"saltpeter (?:in the cave band|over the floor) (\d+)", ore))
                if int(v.group(1)) >= 18 and crust == 0:
                    fails.append("ore: no saltpeter crust in Level 8's caves of a layout %s world" % v.group(1))
                elif int(v.group(1)) < 18 and crust > 0:
                    fails.append("ore: %d saltpeter in Level 8's caves of a layout %s world" % (crust, v.group(1)))
                # Bauxite, ilmenite and chromite in (and over) the cave band come with layout 19 and not before
                for family in ("bauxite", "ilmenite", "chromite"):
                    near = sum(int(c) for c in re.findall(r"%s (?:in the cave band|over the floor) (\d+)" % family, ore))
                    if int(v.group(1)) >= 19 and near == 0:
                        fails.append("ore: no %s in Level 8's caves of a layout %s world" % (family, v.group(1)))
                    elif int(v.group(1)) < 19 and near > 0:
                        fails.append("ore: %d %s in Level 8's caves of a layout %s world" % (near, family, v.group(1)))
        if a.only_ore:
            for f in fails:
                print("FAIL:", f)
            return 1 if fails else 0
        # A dummy to drink with (the first try may only load chunks)
        for _ in range(20):
            line = ask(srv, "/backrooms dummy place 0", r"Dummy #|Found nowhere|loading|try again", 60)
            if line and "Dummy #" in line:
                break
            time.sleep(4)
        # The water class follows the water between containers (a bucket into a bowl, mixing takes the worse, a bowl split off a stack)
        line = ask(srv, "/backrooms smalltest pour", r"smalltest pour:|No such|needs |thirst is off", 30)
        print((line or "no answer for pour").split("] ", 1)[-1])
        if not line or "ALL OK" not in line:
            fails.append("pour: the water class did not follow the water: " + (line or "no answer"))
        placed_at = None
        if not a.only_faceling:
            line = ask(srv, "/backrooms smalltest placed set", r"smalltest placed:|No such|needs |thirst is off", 30)
            print((line or "no answer for placed set").split("] ", 1)[-1])
            if not line or "ALL OK" not in line:
                fails.append("placed: the water class did not follow the water in set-down containers: " + (line or "no answer"))
            placed_at = re.search(r"set at (-?\d+) (-?\d+) (-?\d+)", line or "")
        # Searching a prop (hold right-click): the fridge gives food and turns into the fridge ajar, a prop with no emptied block is remembered,
        # a full inventory drops what it cannot take, and a searched prop breaks into its materials only
        search_at = None
        if not a.only_faceling:
            line = ask(srv, "/backrooms smalltest search set", r"smalltest search:|No such|needs ", 30)
            print((line or "no answer for search set").split("] ", 1)[-1])
            if not line or "ALL OK" not in line:
                fails.append("search: " + (line or "no answer"))
            search_at = re.search(r"set at (-?\d+) (-?\d+) (-?\d+)", line or "")
        # What sawing a full or searched prop pays, a stripped prop set down, a popper gift searched, a stack of filled bowls drunk from
        if not a.only_faceling:
            line = ask(srv, "/backrooms smalltest fixes", r"smalltest fixes:|No such|needs |not a Backrooms|found no", 60)
            print((line or "no answer for fixes").split("] ", 1)[-1])
            if not line or "ALL OK" not in line:
                fails.append("fixes: " + (line or "no answer"))
        for liquid in () if a.only_faceling else ("waterportion", "juiceportion-apple", "milkportion", "ciderportion-apple", "ciderportion-mead", "spiritportion-mead",
                       "vinegarportion", "honeyportion", "boilingwaterportion", "saltwaterportion"):
            for container in ("bowl-blue-fired", "jug-blue-fired"):
                line = ask(srv, "/backrooms smalltest sip %s 20 -1 %s" % (liquid, container), r"smalltest sip:|No such|Put a straw", 30)
                print((line or "no answer for " + liquid).split("] ", 1)[-1])
        # The Faceling's warning: a grown one set off by a noise at a dummy 3 blocks off stares first, then shoves
        line = None
        for _ in range(10):
            line = ask(srv, "/backrooms dummy place 0", r"Dummy #\d+ at|Found nowhere|loading|try again", 60)
            if line and re.search(r"Dummy #\d+ at", line):
                break
            time.sleep(4)
        print("dummy:", (line or "none").split("] ", 1)[-1])
        m = re.search(r"at (-?\d+) (-?\d+) (-?\d+)", line or "")
        if m:
            x, z = m.group(1), m.group(3)
            ask(srv, "/backrooms entitylog on", r"ntity|log", 10)
            # The Faceling goes down 3 blocks off in a random direction, and it only has an outburst at someone it has a clear
            # line to (Facelings.Listen: Senses.ClearLine): a wall between them is a correct "no outburst", not a bug. So put
            # one down and make the noise, and if no outburst starts, put another down (another direction) and try again.
            mark = srv.mark()
            outburst, tell = [], False
            for attempt in range(10):
                srv.cmd("/backrooms encounter faceling ambient %s %s 3" % (x, z))
                time.sleep(4)
                srv.cmd("/backrooms dummy noise 1")
                time.sleep(9)
                outburst = [l for l in srv.since(mark) if "outburst" in l]
                if any("outburst at" in l for l in outburst):
                    time.sleep(3)   # (it finishes: stare, gesture, shove)
                    outburst = [l for l in srv.since(mark) if "outburst" in l]
                    break
                print("  (no outburst on try %d: no clear line to the dummy, or no ready Faceling)" % (attempt + 1))
            for l in srv.since(mark):
                print("  >", l[-200:])
            for l in outburst:
                print("FACELING:", l)
            tell = any("stares" in l for l in outburst) and any("shoves" in l for l in outburst)
            print("faceling tell: " + ("PASS" if tell else "FAIL (no stare and shove lines)"))
            if not tell:
                fails.append("faceling tell: no stare and shove lines")
        else:
            fails.append("faceling tell: no dummy placed")
        bad = [l for l in srv.since(0) if re.search(r"\[backrooms\].*(error|exception)|\[Server Error\]|vanilla drinks:", l, re.I)]
        # The set-down containers' classes survive a restart of the server (same world, same data)
        if placed_at:
            srv.stop()
            srv = LayoutServer(a.mods, data, a.port, 0)
            if not srv.ready.wait(600):
                fails.append("placed: the server did not start again")
            else:
                time.sleep(3)
                line = None
                for _ in range(20):
                    line = ask(srv, "/backrooms smalltest placed check %s %s %s" % (placed_at.group(1), placed_at.group(2), placed_at.group(3)), r"smalltest placed:|loading|No such|needs |thirst is off|check needs", 30)
                    if line and "smalltest placed:" in line:
                        break
                    time.sleep(4)
                print((line or "no answer for placed check").split("] ", 1)[-1])
                if not line or "ALL OK" not in line:
                    fails.append("placed: after a restart: " + (line or "no answer"))
                bad += [l for l in srv.since(0) if re.search(r"\[backrooms\].*(error|exception)|\[Server Error\]|vanilla drinks:", l, re.I)]
        if search_at:
            srv.stop()
            srv = LayoutServer(a.mods, data, a.port, 0)
            if not srv.ready.wait(600):
                fails.append("search: the server did not start again")
            else:
                time.sleep(3)
                line = None
                for _ in range(20):
                    line = ask(srv, "/backrooms smalltest search check %s %s %s" % (search_at.group(1), search_at.group(2), search_at.group(3)), r"smalltest search:|loading|No such|needs ", 30)
                    if line and "smalltest search: [" in line:
                        break
                    time.sleep(4)
                print((line or "no answer for search check").split("] ", 1)[-1])
                if not line or "ALL OK" not in line:
                    fails.append("search: after a restart: " + (line or "no answer"))
        for l in bad[:10]:
            print("LOG:", l)
        for f in fails:
            print("FAIL:", f)
        return 1 if bad or fails else 0
    finally:
        srv.stop()


if __name__ == "__main__":
    sys.exit(main())
