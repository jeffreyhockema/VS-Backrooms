"""Headless check of the pieces that come away whole (BackroomsDismantle).

    python tools/aitest/dismantletest.py --mods <Mods dir with backroomsss> [--port 43270] [--work DIR]

Boots a server and runs `/backrooms blocksweep`, which for every block with the behaviour checks that the right
tool (a saw, or a hammer for the metal pieces) takes it away whole as one block of the same piece, and that the
other tool and bare hands do not (they get the usual salvage). The summary must name at least MIN pieces and none
that threw.
"""
import argparse
import os
import re
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import run  # noqa: E402  (Server)

MIN = 300  # the pieces the behaviour is on (321 when written); falls if one is dropped by mistake


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--mods", required=True)
    ap.add_argument("--port", type=int, default=43270)
    ap.add_argument("--work", default=None)
    a = ap.parse_args()
    work = a.work or tempfile.mkdtemp(prefix="dismantle-")
    srv = run.Server(a.mods, os.path.join(work, "data"), a.port)
    if not srv.ready.wait(1500):
        srv.stop()
        raise SystemExit("server did not start")
    time.sleep(5)
    try:
        mark = srv.mark()
        srv.cmd("/backrooms blocksweep")
        time.sleep(30)
        out = srv.since(mark)
        line = next((l for l in out if "blocksweep:" in l and "tried" in l), "")
        print(line)
        m = re.search(r"(\d+) take-whole pieces checked, (\d+) threw", line)
        ok = bool(m) and int(m.group(1)) >= MIN and m.group(2) == "0"
        print(("PASS" if ok else "FAIL") + " dismantle sweep")
        return 0 if ok else 1
    finally:
        srv.stop()


if __name__ == "__main__":
    sys.exit(main())
