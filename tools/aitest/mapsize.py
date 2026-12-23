#!/usr/bin/env python3
"""Does a world with a World width and length of its own lay everything out round one middle?

    python tools/aitest/mapsize.py --mods <Mods folder> [--width 512000] [--level-size 200] [--made-by <older Mods>] [--port 42951]

The game applies the chosen size to a new world only after the mods have started, so what is asked for early (worldgen, the
spawn) and late (the creatures' director) must still agree, and go on agreeing after a restart (BackroomsWorld.LayoutCentre).
Makes a world, asks worldgen which level the spawn lies in, has the director put a straw dummy down in Level 0 and asks
worldgen about that spot; restarts and asks again. With --made-by the first session runs on an older build of the mod (one
that had the fault), and the checks are made on the world as this build finds it. Exits 1 on a FAIL.
"""
import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile
import threading
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import run  # noqa: E402

LOW = {"creationflags": subprocess.IDLE_PRIORITY_CLASS} if os.environ.get("GATE_LOW") == "1" and os.name == "nt" else {}


class Server(run.Server):
    def __init__(self, mods, data, port, width, level_size):
        self.lines, self.lock, self.ready = [], threading.Lock(), threading.Event()
        cfg = ("{ Port: %d, WorldConfig: { Seed: '12345', WorldType: 'backrooms', PlayStyle: 'backrooms', WorldConfiguration: "
               "{ worldWidth: '%d', worldLength: '%d', backroomsLevelSize: '%d' } } }" % (port, width, width, level_size))
        self.p = subprocess.Popen([self.find_server(), "--dataPath", data, "--addModPath", mods.replace("\\", "/"), "--withconfig", cfg],
                                  stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, bufsize=0, **LOW)
        threading.Thread(target=self.read, daemon=True).start()

    def up(self):
        if not self.ready.wait(600):
            raise SystemExit("the server did not start:\n" + "\n".join(self.lines[-15:]))
        time.sleep(2)
        return self

    def column(self, x=None, z=None):
        """(x, z, level) as worldgen has it, of a column or of the spawn; None if it never answers."""
        for _ in range(25):
            m = self.mark()
            self.cmd("/backrooms column" + ("" if x is None else " %s %s" % (x, z)))
            r = self.wait(lambda l: re.search(r"Column (-?\d+), (-?\d+).*?Level (\S+?)[,:]", l) or ("not loaded" in l and l), m, 30)
            if hasattr(r, "group"):
                return r.groups()
            time.sleep(1)
        return None

    def dummy(self):
        """Where the director puts a dummy down when asked for Level 0, or None."""
        for _ in range(25):  # the first tries may only load chunks
            m = self.mark()
            self.cmd("/backrooms dummy place 0")
            r = self.wait(lambda l: run.DUMMY_RE.search(l) or ("try again" in l and l), m, 90)
            if hasattr(r, "group"):
                return r.group(2), r.group(4)
            time.sleep(4)
        return None


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--mods", required=True)
    ap.add_argument("--made-by")
    ap.add_argument("--width", type=int, default=512000)
    ap.add_argument("--level-size", type=int, default=100)
    ap.add_argument("--port", type=int, default=42951)
    a = ap.parse_args()
    data, fails, srv = tempfile.mkdtemp(prefix="mapsize-"), [], None

    def check(name, got):
        ok = got is not None and got[2] == "0"
        print("%s %s: %s" % ("PASS" if ok else "FAIL", name, got), flush=True)
        if not ok:
            fails.append(name)

    try:
        srv = Server(a.made_by or a.mods, data, a.port, a.width, a.level_size).up()
        spawn = srv.column()
        if a.made_by:
            # the fault itself: the spawn past the map's edge (None: its chunks never load), or the director's Level 0 not worldgen's
            at = srv.dummy()
            print("made by the older build: spawn %s; where its director sees Level 0, its worldgen has %s" % (
                spawn, at and srv.column(*at)), flush=True)
        else:
            check("a new world's spawn lies in Level 0", spawn)
            at = srv.dummy()
            check("where the director sees Level 0, worldgen does too", at and srv.column(*at))
        srv.stop()
        srv = Server(a.mods, data, a.port, a.width, a.level_size).up()
        if spawn or not a.made_by:  # (an older build's spawn past the edge is found anew: the next check)
            check("after a restart the first spawn still lies in Level 0", spawn and srv.column(*spawn[:2]))
        check("and so does the spawn point as it is now", srv.column())
        at = srv.dummy()
        check("and director and worldgen agree", at and srv.column(*at))
        for l in srv.lines:
            if "layout centre" in l or "too small for every level" in l:
                print("log: " + l.split("[backrooms] ")[-1])
    finally:
        if srv is not None:
            srv.stop()
        shutil.rmtree(data, ignore_errors=True)
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
