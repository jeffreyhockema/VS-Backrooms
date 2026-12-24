"""Client test rig: runs the real game client against a dedicated test server, off-screen, from a scenario file.

    python tools/clientrig/rig.py --mods <Mods dir with backroomsss> --scenario tools/clientrig/scenarios/boot.yaml
                                  [--seed 424242] [--port 42897] [--out review/clientrig/<date>] [--keep-open] [--dry-run]

See docs/DEVELOPING.md, section "Client rig". The steps of a scenario (a YAML or JSON list):

    bot: <shotbot line>                 any shotbot command (cmd /backrooms ..., tp, look, ready, wait, shot, ...)
    cmd: /backrooms menace              a chat line from the client, then wait for its reply (shorthand for bot cmd + waitchat)
    server: <console line>              a line on the server console (/backrooms commands run as the server; /time ...)
    nearest_gate: 2                     goto Level 1 repeatedly until its nearest gate leads to Level 2 (2@3: from Level 3)
    face: megplacard                    /backrooms rig face <text> and turn the camera to what it finds
    expect_chat: <text>  [timeout=N]    a chat line (tags stripped, case ignored) containing text arrives; N seconds, default 15
    expect_log: <text>   [timeout=N]    a line of the server log or the client log contains text
    expect_joinchat: <text>             a chat line since joining (even one sent before the first step) contains text
    expect_no_startup_issues:           the client log has no "Captured N issues during startup"
    expect_no_log: <text>               no line of the server or client log contains text
    expect_shot: <name>                 SHOTBOT_DIR/<name>.png exists and is bigger than 20 KB
    expect_telemetry: <ev>              a JSON Lines event with "ev": <ev> is in the server data dir (fails if there is no telemetry)
    shot: <name>                        screenshot (a bot shot, with a pause for the frame to settle)
    sleep: <ms>                         wait
    note: <text>                        a line in the report
    qcmd / use / drop / cmdseq are ShotBot verbs too (bot: use 300, bot: drop 2): see docs/DEVELOPING.md
    showcase: <level> [prefix]          the level's showcase spots (/backrooms showcase): for each, its setup commands, tp, look, shot <prefix>-<nn>-<name>
Any step may instead be a mapping: {expect_chat: "text", timeout: 70}. Each step passes or fails; the run continues.
"""
import argparse
import ctypes
import glob
import json
import os
import re
import shutil
import subprocess
import sys
import threading
import time
from ctypes import wintypes

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(REPO, "tools", "shotbot"))
import batch  # noqa: E402  (make_sheet, save_shot, the game paths)

GAME = batch.GAME
CLIENT, SERVER = batch.CLIENT, batch.SERVER
RIG_ROOT = os.environ.get("BACKROOMS_RIG_ROOT") or os.path.join(os.environ.get("LOCALAPPDATA", os.path.expanduser("~")), "backrooms-clientrig")
MUTED = ("masterSoundLevel", "soundLevel", "entitySoundLevel", "ambientSoundLevel", "weatherSoundLevel", "musicLevel")


def running_clients():
    """Process ids of every game client (Vintagestory.exe) running on this machine."""
    try:
        out = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Vintagestory.exe", "/FO", "CSV", "/NH"], capture_output=True, text=True, timeout=30).stdout
    except (OSError, subprocess.SubprocessError):
        return []
    return [line.split('","')[1] for line in out.splitlines() if line.lower().startswith('"vintagestory.exe"')]


VS_LOCK = os.path.join(os.environ.get("LOCALAPPDATA", os.path.expanduser("~")), "vs-client.lock")


def take_vs_lock(maxwait=1500):
    """The machine's convention (%LOCALAPPDATA%\\vs-client.lock: mkdir to take, an owner file inside, rmdir to release) that every
    session takes before it starts a Vintage Story client: a client started while another one runs hands its arguments to it and
    exits with code 0 (and the running one leaves its world). Used when rig.py runs without rig-locked.sh. A lock untouched for
    45 minutes is a dead run's. Not taken after maxwait: the caller goes on (the running-client check still applies)."""
    end = time.time() + maxwait
    while True:
        try:
            os.mkdir(VS_LOCK)
            with open(os.path.join(VS_LOCK, "owner"), "w") as f:
                f.write(f"backrooms rig {RIG_ROOT} {time.strftime('%Y-%m-%d %H:%M:%S')} pid {os.getpid()}\n")
            return True
        except FileExistsError:
            try:
                if time.time() - os.path.getmtime(VS_LOCK) > 45 * 60:
                    shutil.rmtree(VS_LOCK, ignore_errors=True)
                    continue
            except OSError:
                continue
        except OSError:
            return False
        if time.time() > end:
            log("vs-client.lock still held after %d s: going on without it" % maxwait)
            return False
        time.sleep(5)


def release_vs_lock():
    """Only a lock that is still ours (its owner file names this process)."""
    try:
        with open(os.path.join(VS_LOCK, "owner"), errors="replace") as f:
            mine = f"pid {os.getpid()}" in f.read()
        if mine:
            shutil.rmtree(VS_LOCK, ignore_errors=True)
    except OSError:
        pass



def log(msg):
    print(time.strftime("%H:%M:%S"), msg, flush=True)


def read(path):
    try:
        with open(path, encoding="utf-8", errors="replace") as f:
            return f.read()
    except OSError:
        return ""



TAGS = re.compile(r"<[^>]+>")


def clean(s):
    return TAGS.sub("", s).replace("&amp;", "&").replace("&lt;", "<").replace("&gt;", ">")


# ---------------------------------------------------------------- windows

user32 = ctypes.windll.user32
user32.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
user32.SetWindowPos.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_int, wintypes.UINT]
user32.SetForegroundWindow.argtypes = [wintypes.HWND]
user32.ShowWindow.argtypes = [wintypes.HWND, ctypes.c_int]
user32.IsIconic.argtypes = [wintypes.HWND]
user32.IsWindowVisible.argtypes = [wintypes.HWND]
user32.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
user32.GetWindowTextLengthW.argtypes = [wintypes.HWND]
user32.GetShellWindow.restype = wintypes.HWND
user32.GetWindowRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
ENUMPROC = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
SWP_NOSIZE, SWP_NOZORDER, SWP_NOACTIVATE, SW_SHOWNOACTIVATE = 0x1, 0x4, 0x10, 4
user32.GetForegroundWindow.restype = wintypes.HWND


def windows_of(pid):
    """(hwnd, title) of the visible top-level windows of a process."""
    found = []

    def cb(hwnd, _):
        p = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(p))
        if p.value == pid and user32.IsWindowVisible(hwnd):
            n = user32.GetWindowTextLengthW(hwnd)
            buf = ctypes.create_unicode_buffer(n + 1)
            user32.GetWindowTextW(hwnd, buf, n + 1)
            found.append((hwnd, buf.value))
        return True

    user32.EnumWindows(ENUMPROC(cb), 0)
    return found


def move_offscreen(pid, timeout=20, restore_to=None):
    """HARD RULE: call this only once the world is in (the level has finalized, ready.txt exists), always with SWP_NOACTIVATE, and
    follow it with the focus handed to the shell. A move during the loading screen crashed a client (vanilla shader error,
    2026-10-25), and a window left on-screen takes the user's keyboard. Never minimize the window.
    Moves the client's window to x = -4000 without activating it, restores it if minimized, hands focus to the shell.
    """
    t0 = time.time()
    while time.time() - t0 < timeout:
        wins = windows_of(pid)
        if wins:
            hwnd = max(wins, key=lambda w: len(w[1]))[0]
            if user32.IsIconic(hwnd):
                user32.ShowWindow(hwnd, SW_SHOWNOACTIVATE)
            # left of the whole virtual screen (a monitor to the left of the primary would show x = -4000)
            vx, vw = user32.GetSystemMetrics(76), user32.GetSystemMetrics(78)
            x = min(-4000, vx - 2000)
            user32.SetWindowPos(hwnd, 0, x, 200, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE)
            target = restore_to if restore_to else user32.GetShellWindow()
            user32.SetForegroundWindow(target)
            if user32.GetForegroundWindow() == hwnd:
                user32.SetForegroundWindow(user32.GetShellWindow())
            time.sleep(0.5)
            r = wintypes.RECT()
            user32.GetWindowRect(hwnd, ctypes.byref(r))
            iconic = bool(user32.IsIconic(hwnd))
            has_focus = user32.GetForegroundWindow() == hwnd
            log(f"window moved off-screen: left {r.left}, iconic {iconic}, still foreground {has_focus}")
            return (r.right < vx) and not iconic and not has_focus
        time.sleep(0.5)
    return False


def kill_tree(pid):
    subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)


# ---------------------------------------------------------------- server

class Server:
    def __init__(self, mods, data, port, seed, world=None):
        self.lines, self.lock, self.ready = [], threading.Lock(), threading.Event()
        # A scenario's `world:` (worldType, playStyle, worldClimate) makes another kind of world, e.g. the
        # Backrooms climate in a standard world (GitHub #5); world settings go under WorldConfiguration.
        w = dict(world or {})
        wt, ps = w.pop("worldType", "backrooms"), w.pop("playStyle", "backrooms")
        extra = ", ".join("%s: '%s'" % kv for kv in w.items())
        # (ClientConnectionTimeout: on a busy machine the client takes longer to load than the 150 s after which the game drops it)
        cfg = "{ Port: %d, ClientConnectionTimeout: 900, WorldConfig: { Seed: '%s', WorldType: '%s', PlayStyle: '%s'%s } }" % (
            port, seed, wt, ps, (", WorldConfiguration: { %s }" % extra) if extra else "")
        if os.environ.get("BACKROOMS_RIG_AUTOSAVE") != "1":
            # No autosave (BACKROOMS_RIG_AUTOSAVE=1 turns it back on): every autosave pauses the server for a moment and, when a
            # client is in the world, resumes it with "A client reconnected, resuming game calendar", which restarts a calendar that
            # /time stop had stopped; one in the middle of a long step also stalls the chunk thread
            with open(os.path.join(data, "servermagicnumbers.json"), "w") as f:
                f.write('{ "ServerAutoSave": 86400 }')
        self.out = open(os.path.join(data, "console.txt"), "w", encoding="utf-8")
        self.p = subprocess.Popen([SERVER, "--dataPath", data, "--addModPath", mods, "--withconfig", cfg], cwd=GAME,
                                  stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, bufsize=0)
        threading.Thread(target=self._read, daemon=True).start()

    def _read(self):
        for raw in iter(self.p.stdout.readline, b""):
            s = raw.decode("utf-8", "replace").rstrip()
            with self.lock:
                self.lines.append(s)
            self.out.write(s + "\n")
            self.out.flush()
            if "Dedicated Server now running" in s:
                self.ready.set()

    def cmd(self, c):
        with self.lock:
            self.lines.append(">>> " + c)
        self.p.stdin.write((c + "\r\n").encode("utf-8"))
        self.p.stdin.flush()

    def text(self):
        with self.lock:
            return "\n".join(self.lines)

    def stop(self):
        try:
            self.cmd("/stop")
            self.p.wait(120)
        except Exception:  # noqa: BLE001
            kill_tree(self.p.pid)


# ---------------------------------------------------------------- setup

def prepare_client_data(data):
    os.makedirs(data, exist_ok=True)
    shutil.rmtree(os.path.join(data, "Logs"), ignore_errors=True)
    src = os.path.join(os.environ.get("APPDATA", ""), "VintagestoryData", "clientsettings.json")
    if not os.path.exists(src):
        sys.exit(f"no clientsettings.json at {src}; run the game once")
    with open(src, encoding="utf-8-sig") as f:
        s = json.load(f)
    s.setdefault("stringListSettings", {})["modPaths"] = ["Mods"]
    # BACKROOMS_RIG_LANG=es-es: a player whose game speaks another language than the server (whose own is en)
    if os.environ.get("BACKROOMS_RIG_LANG"):
        s.setdefault("stringSettings", {})["language"] = os.environ["BACKROOMS_RIG_LANG"]
    ints = s.setdefault("intSettings", {})
    ints["viewDistance"] = 128
    # Always a plain window, whatever the player's own game uses: a fullscreen client covers the screen while it loads
    # and cannot be moved off it afterwards (gameWindowMode 0 windowed, 1 fullscreen, 2 borderless)
    ints["gameWindowMode"] = 0
    ints["screenWidth"], ints["screenHeight"] = 1920, 1080
    for k in MUTED:
        ints[k] = 0
    if os.environ.get("BACKROOMS_RIG_SOUND"):
        # sounds that must really play (Closed Captions captions only what is playing): every level on, the master at
        # 1 % whatever the value (the user asked: the rig plays beside their own work, sounds and music at 1 % at most),
        # and the music at 1 % of that
        for k in MUTED:
            ints[k] = 100
        ints["masterSoundLevel"] = 1
        ints["musicLevel"] = 1
    if os.environ.get("BACKROOMS_RIG_UNCAPPED"):
        # frame-rate measurements (shotbot's `fps`): a vsync or fps cap hides the cost of a level behind the cap
        ints["vsyncMode"] = 0
        ints["maxFps"] = 1000
    with open(os.path.join(data, "clientsettings.json"), "w", encoding="utf-8") as f:
        json.dump(s, f, indent=2)


def build_in(mods):
    """The Backrooms build in a mods dir: the backroomsss folder, or else a release zip (backroomsss_*.zip), or None."""
    if os.path.exists(os.path.join(mods, "backroomsss")):
        return os.path.join(mods, "backroomsss")
    zips = sorted(glob.glob(os.path.join(mods, "backroomsss_*.zip")))
    return zips[-1] if zips else None


def prepare_mods(mods, root):
    """The client's mods dir gets the shotbot beside the Backrooms build. The server gets a dir with the Backrooms build only.
    The build may be a release zip, to test what players install (the zip's assets.pack, src/Packing)."""
    build = build_in(mods)
    if not build:
        sys.exit(f"no backroomsss build in {mods}")
    dll = os.path.join(batch.SHOTBOT_BUILD, "shotbot.dll")
    src = os.path.join(REPO, "tools", "shotbot", "ShotBot.cs")
    # rebuilt when the source is newer: a dll built once and kept missed verbs added later (camyaw ran as a no-op)
    if not os.path.exists(dll) or os.path.getmtime(src) > os.path.getmtime(dll):
        log("building the shotbot")
        dn = os.path.join(os.environ.get("LOCALAPPDATA", ""), "Microsoft", "dotnet", "dotnet.exe")
        subprocess.run([dn, "build", os.path.join(REPO, "tools", "shotbot"), "-nologo", "-clp:NoSummary"], check=True)
    batch.ensure_shotbot(mods)
    smods = os.path.join(root, "servermods")
    shutil.rmtree(smods, ignore_errors=True)
    if os.path.isdir(build):
        shutil.copytree(build, os.path.join(smods, "backroomsss"))
    else:
        os.makedirs(smods)
        shutil.copy(build, smods)
    return smods


# ---------------------------------------------------------------- the run

class Run:
    def __init__(self, a):
        self.a = a
        self.root = os.path.join(RIG_ROOT, "run")
        self.botdir = os.path.join(self.root, "bot")
        self.sdata = os.path.join(self.root, "server")
        self.cdata = os.path.join(self.root, "client")
        self.steps = []
        self.showcase_shots = []  # (the showcase step's shots, copied out with the others)
        self.notes = []
        self.marks = 0
        self.chat_off = 0
        self.player = None
        self.srv = self.client = None
        self.crash = None

    # -- bot
    def bot(self, line, timeout=90):
        """Appends a line (and a mark behind it); waits until the bot has done both."""
        self.marks += 1
        tag = f"__s{self.marks}__"
        for attempt in range(20):
            try:
                with open(os.path.join(self.botdir, "commands.txt"), "a", encoding="utf-8") as f:
                    f.write(line + "\nmark " + tag + "\n")
                break
            except PermissionError:
                # the client holds the file for a moment while it reads it (4 steps in 3700 failed so in one long run)
                if attempt == 19:
                    raise
                time.sleep(0.1)
        end = time.time() + timeout
        while time.time() < end:
            if tag in read(os.path.join(self.botdir, "marks.txt")):
                return True
            if self.client.poll() is not None:
                self.crash = self.crash or f"the client exited (code {self.client.returncode}) during: {line}"
                return False
            time.sleep(0.3)
        return False

    def chat_text(self):
        return read(os.path.join(self.botdir, "chat.txt"))

    def chat_since(self):
        # (the bot's own "#mark" lines are not chat)
        return chr(10).join(l for l in clean(self.chat_text()[self.chat_off:]).splitlines() if not l.startswith("#mark"))

    def mark_chat(self):
        self.chat_off = len(self.chat_text())

    def client_log(self):
        return read(os.path.join(self.cdata, "Logs", "client-main.log"))

    def server_log(self):
        return read(os.path.join(self.sdata, "Logs", "server-main.log")) + "\n" + (self.srv.text() if self.srv else "")

    # -- start up
    def start(self):
        a = self.a
        shutil.rmtree(self.root, ignore_errors=True)
        for d in (self.botdir, self.sdata):
            os.makedirs(d, exist_ok=True)
        prepare_client_data(self.cdata)
        smods = prepare_mods(a.mods, self.root)
        log("starting the server")
        self.srv = Server(smods, self.sdata, a.port, a.seed, getattr(a, "world", None))
        # (a server that exits, e.g. its port taken by another project's rig, fails at once instead of after the 10 minutes)
        t0 = time.time()
        while not self.srv.ready.wait(2):
            if self.srv.p.poll() is not None:
                tail = " | ".join(l for l in self.srv.text().splitlines()[-40:] if "Exception" in l or "error" in l.lower())[:300]
                raise RuntimeError(f"the server exited (code {self.srv.p.returncode}) before it came up: {tail}; see " + os.path.join(self.sdata, "console.txt"))
            if time.time() - t0 > 600:
                raise RuntimeError("the server did not come up in 10 minutes; see " + os.path.join(self.sdata, "console.txt"))
        log("server ready")
        self.fore = user32.GetForegroundWindow()  # (the user's terminal: focus goes back to it)
        env = dict(os.environ, SHOTBOT_DIR=self.botdir)
        args = [CLIENT, "--dataPath", self.cdata, "--addModPath", a.mods, "-c", f"localhost:{a.port}"]
        # The game client is single-instance: a second Vintagestory.exe hands its arguments to the one already running (which then
        # leaves its own server for ours) and exits with code 0. So a start waits for any other client (another rig, another
        # session) to close, and happens under %LOCALAPPDATA%\\vs-client.lock, which other sessions' scripts take before their own
        # client (rig-locked.sh holds it for the whole run and says so in VS_CLIENT_LOCK_HELD). A client that nevertheless exits
        # at once with code 0 (it handed itself to a client that started in the same moment) is relaunched, and so is one refused
        # with "Bad game session" (two logins of one account in the same moment) instead of waiting out the 15 minutes.
        # Up to 5 attempts.
        for attempt in range(1, 6):
            have_vs = False if os.environ.get("VS_CLIENT_LOCK_HELD") else take_vs_lock()
            try:
                t_wait = time.time()
                while running_clients():
                    if time.time() - t_wait > 1800:
                        raise RuntimeError("another game client kept running for 30 minutes; it would be taken over by ours")
                    if int(time.time() - t_wait) % 60 < 5:
                        log("another game client is running (the client is single-instance); waiting for it to close")
                    time.sleep(5)
                log("starting the client" + ("" if attempt == 1 else f" (attempt {attempt})") + " (its window takes focus once; it is moved off-screen when the world has loaded)")
                log0 = self.client_log()
                bad0 = log0.count("Bad game session")
                self.client = subprocess.Popen(args, env=env, cwd=GAME, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
                # in the world = the bot has written ready.txt (the level finalized; status.txt only appears after its first command)
                t0 = time.time()
                why = None
                while time.time() - t0 < 900:
                    if have_vs and time.time() - t0 > 25:
                        release_vs_lock()   # (the client has taken its single-instance pipe by now)
                        have_vs = False
                    if self.client.poll() is not None:
                        if self.client.returncode == 0 and time.time() - t0 < 90 and not os.path.exists(os.path.join(self.botdir, "ready.txt")):
                            why = "the client exited at once with code 0 (it handed itself to another running client)"
                            break
                        raise RuntimeError(f"the client exited (code {self.client.returncode}) before the world loaded; {self.crash_info()}")
                    if os.path.exists(os.path.join(self.botdir, "ready.txt")):
                        break
                    if self.crash_info():
                        raise RuntimeError("the client crashed while loading; " + self.crash)
                    cl = self.client_log()
                    if cl.count("Bad game session") > bad0 or (len(cl) < len(log0) and "Bad game session" in cl):   # (a new log file starts the count again)
                        why = "login refused (Bad game session)"
                        break
                    time.sleep(1)
                else:
                    raise RuntimeError("the client did not reach the world in 15 minutes")
            finally:
                if have_vs:
                    release_vs_lock()
            if why is None:
                break
            if self.client.poll() is None:
                kill_tree(self.client.pid)
            self.notes.append(f"client start attempt {attempt}: {why}; relaunched")
            log(f"{why}; relaunching")
            time.sleep(8 + 7 * attempt)
        else:
            raise RuntimeError("the client could not be started or logged in in 5 attempts (last: " + str(why) + ")")
        log("the client is in the world")
        time.sleep(6)
        if not move_offscreen(self.client.pid, restore_to=getattr(self, "fore", None)):
            self.notes.append("WARNING: the window could not be confirmed off-screen, not minimized and without focus")
        self.find_player()
        if self.player:
            self.srv.cmd("/op " + self.player)
            time.sleep(1.5)
        else:
            self.notes.append("WARNING: no player name found in the server log; /op not sent")
        self.bot("closeguis")
        self.mark_chat()

    def crash_info(self):
        for p in glob.glob(os.path.join(self.cdata, "Logs", "*crash*")):
            self.crash = self.crash or "client crash log: " + p
            return self.crash
        return None

    def find_player(self):
        text = self.server_log()
        for pat in (r"identification\. Name: (\S+)", r"(\S+) \[[^\]]*\] joins", r"(\S+) joins", r"Player (\S+) joined", r"(\S+) \[[^\]]*\] .*?joined"):
            m = re.search(pat, text)
            if m:
                self.player = m.group(1)
                log("player " + self.player)
                return

    # -- steps
    def run_step(self, n, step):
        items = dict(step)
        timeout = items.pop("timeout", None)
        known = items.pop("known", None)
        kind, text = next(iter(items.items()))
        text = "" if text is None else str(text)
        m = re.search(r"\s+timeout=(\d+)\s*$", text)
        if m:
            timeout = int(m.group(1))
            text = text[:m.start()]
        t0 = time.time()
        try:
            ok, detail = self.do(kind, text, timeout)
        except Exception as e:  # noqa: BLE001
            ok, detail = False, "error: %r" % e
        if not ok and known:
            detail = "KNOWN MOD FINDING (" + str(known) + "): " + detail
        self.steps.append(dict(n=n, kind=kind, text=text, ok=ok, known=bool(known) and not ok, detail=detail, secs=time.time() - t0))
        log(f"step {n} {kind}: {text}  ->  {'ok' if ok else ('KNOWN' if known else 'FAIL')} {detail}")

    def do(self, kind, text, timeout):
        if self.client.poll() is not None:
            self.crash = self.crash or self.crash_info() or f"the client exited (code {self.client.returncode}) before step: {kind} {text}"
            return False, "the client is not running"
        if kind == "bot":
            return self.bot(text, timeout or 90), ""
        if kind == "cmd":
            self.mark_chat()
            ok = self.bot("cmd " + text, 30)
            got = self.bot("waitchat " + str((timeout or 15) * 1000), 40 + (timeout or 15)) and bool(self.chat_since().strip())
            reply = self.chat_since()
            # the game ends every command error with "For help, type /help <command>": a refused command is a failed step
            refused = "For help, type" in reply
            ok = ok and got and not refused
            return ok, ("REFUSED " if refused else "reply: " if got else "NO REPLY ") + " | ".join(reply.strip().splitlines()[:3])[:300]
        if kind == "showcase":
            # "<level> [prefix]": ask for the level's spots, then shoot each (setup commands, tp, look, shot)
            parts = text.split()
            level, prefix = parts[0], (parts[1] if len(parts) > 1 else parts[0])
            self.mark_chat()
            self.bot("cmd /backrooms showcase " + level, 30)
            self.bot("waitchat 15000", 40)
            time.sleep(1.5)
            spots = [l.strip() for l in self.chat_since().splitlines() if l.strip().startswith("spot ")]
            if not spots:
                return False, "no showcase spots: " + self.chat_since().strip()[:200]
            good = 0
            for line in spots:
                head, _, setup = line.partition("|")
                f = head.split()
                i, name, x, y, z, h, pitch = f[1], f[2], f[3], f[4], f[5], f[6], f[7]
                self.bot(f"tp {x} {y} {z}", 40)
                self.bot("ready 48", 70)
                for c in [c.strip() for c in setup.split(";") if c.strip()]:
                    self.bot("cmd " + c, 30)
                    self.bot("wait 1500", 10)
                self.bot("wait 2000", 10)
                self.bot("closeguis", 10)
                self.bot(f"look {h} {pitch}", 10)
                self.bot("wait 700", 10)
                shot = f"{prefix}-{int(i):02d}-{name}"
                if os.environ.get("BACKROOMS_RIG_SHOWCASE_FPS"):
                    # frame times at each spot (shotbot `fps`; run with BACKROOMS_RIG_UNCAPPED=1), read from the chat log
                    self.bot(f"fps {os.environ['BACKROOMS_RIG_SHOWCASE_FPS']} {shot}", 90)
                if self.bot("shot " + shot, 60):
                    time.sleep(0.5)
                    p = os.path.join(self.botdir, shot + ".png")
                    if os.path.exists(p) and os.path.getsize(p) > 20 * 1024:
                        good += 1
                        self.showcase_shots.append(shot)
                log(f"  showcase {shot}: {'ok' if os.path.exists(os.path.join(self.botdir, shot + '.png')) else 'no file'}")
            return good == len(spots), f"{good}/{len(spots)} shots"
        if kind == "server":
            self.srv.cmd(text)
            time.sleep(1.0)
            return True, ""
        if kind == "nearest_gate":
            # "<level>[@<from level>]": goto the from level (default 1) again and again until the nearest gate there leads to <level>
            want, _, frm = text.partition("@")
            frm = frm or "1"
            for attempt in range(1, 9):
                self.bot("cmd /backrooms goto " + frm, 30)
                self.bot("wait 3000")
                self.bot("ready 48", 60)
                self.mark_chat()
                self.bot("cmd /backrooms nearest gate", 30)
                self.bot("waitchat 20000", 40)
                end = time.time() + 10
                while "Gate to Level" not in self.chat_since() and time.time() < end:
                    time.sleep(0.5)
                reply = self.chat_since()
                if re.search(r"Gate to Level " + re.escape(want) + "(?![0-9])", reply):
                    self.bot("wait 3000")
                    self.bot("ready 48", 60)
                    return True, f"attempt {attempt}: " + reply.strip().splitlines()[0][:150]
            return False, "no gate to Level " + want + " in 8 tries; last: " + reply.strip()[:150]
        if kind == "face":
            self.mark_chat()
            self.bot("cmd /backrooms rig face " + text, 30)
            self.bot("waitchat 10000", 30)
            m = re.search(r"rig-face (\S+) at (-?\d+) (-?\d+) (-?\d+) dist ([\d.]+) look (-?\d+) (-?\d+)", self.chat_since())
            if not m:
                return False, "not found: " + self.chat_since().strip()[:200]
            self.bot(f"look {m.group(6)} {m.group(7)}")
            return True, f"{m.group(1)} at {m.group(2)} {m.group(3)} {m.group(4)}, {m.group(5)} blocks, look {m.group(6)} {m.group(7)}"
        if kind == "expect_joinchat":
            # A chat line sent on joining, before the steps began (the chat since the last step leaves it out)
            for line in self.chat_text().splitlines():
                if text.lower() in line.lower():
                    return True, line.strip()[:200]
            return False, "not in the chat since joining"
        if kind == "expect_chat":
            needle = text.lower()
            end = time.time() + (timeout or 15)
            while time.time() < end:
                since = self.chat_since()
                for line in since.splitlines():
                    if needle in line.lower():
                        raw = self.chat_text()
                        k = raw.find(line.strip()[:20], self.chat_off)
                        k = raw.find(chr(10), k) if k >= 0 else -1
                        if k >= 0:
                            self.chat_off = k + 1
                        return True, line.strip()[:200]
                if self.client.poll() is not None:
                    return False, "the client exited"
                time.sleep(0.5)
            return False, "no such chat line; chat was: " + " | ".join(self.chat_since().strip().splitlines()[-4:])[:300]
        if kind == "expect_log":
            needle = text.lower()
            end = time.time() + (timeout or 15)
            while True:
                for name, body in (("server", self.server_log()), ("client", self.client_log())):
                    for line in body.splitlines():
                        if needle in line.lower() and not line.startswith(">>>"):
                            return True, f"{name}: {line.strip()[:200]}"
                if time.time() > end:
                    return False, "not in the server or client log"
                time.sleep(1)
        if kind == "expect_no_startup_issues":
            issues = self.startup_issues()
            if not issues:
                return True, "0 captured issues"
            first = next((r.strip() for r in issues[0][1] if "Exception" in r or "Error" in r), "")
            return False, f"Captured {issues[0][0]} issues during startup; first: {first[:200]}"
        if kind == "expect_no_log":
            needle = text.lower()
            for name, body in (("server", self.server_log()), ("client", self.client_log())):
                for line in body.splitlines():
                    if needle in line.lower() and not line.startswith(">>>"):
                        return False, f"{name}: {line.strip()[:200]}"
            return True, ""
        if kind in ("expect_shot", "shot"):
            if kind == "shot":
                self.bot("wait 700")
                if not self.bot("shot " + text, 60):
                    return False, "the bot did not finish the shot"
            p = os.path.join(self.botdir, text + ".png")
            # The frame lands about 2.5 s after the key press, later when the screenshot folder is busy: wait for the file (up to 25 s)
            # instead of failing a shot that arrives a moment later. expect_shot looks once (the file should be there).
            deadline = time.time() + (25 if kind == "shot" else 0)
            size = os.path.getsize(p) if os.path.exists(p) else 0
            while size <= 20 * 1024 and time.time() < deadline:
                time.sleep(0.5)
                size = os.path.getsize(p) if os.path.exists(p) else 0
            return size > 20 * 1024, f"{size // 1024} KB"
        if kind == "expect_telemetry":
            files = glob.glob(os.path.join(self.sdata, "**", "*.jsonl"), recursive=True)
            if not files:
                return False, "no telemetry (*.jsonl) in the server data dir"
            end = time.time() + (timeout or 10)
            while time.time() < end:
                for f in files:
                    for line in read(f).splitlines():
                        if re.search(r'"ev"\s*:\s*"%s"' % re.escape(text), line):
                            return True, line[:200]
                time.sleep(1)
            return False, "no such event in " + ", ".join(os.path.basename(f) for f in files)
        if kind == "sleep":
            time.sleep(float(text) / 1000)
            return True, ""
        if kind == "note":
            self.notes.append(text)
            return True, ""
        return False, "unknown step kind " + kind

    # -- end
    def finish(self, keep_open):
        if keep_open:
            log("--keep-open: leaving the client and server running (client pid %s, server pid %s)"
                % (self.client and self.client.pid, self.srv and self.srv.p.pid))
            return
        if self.client and self.client.poll() is None:
            kill_tree(self.client.pid)
        if self.srv and self.srv.p.poll() is None:
            self.srv.stop()
            if self.srv.p.poll() is None:
                kill_tree(self.srv.p.pid)

    def startup_issues(self):
        lines = self.client_log().splitlines()
        out = []
        for i, line in enumerate(lines):
            m = re.search(r"Captured (\d+) issues? during startup", line)
            if m:
                rest = lines[i + 1:i + 41]
                end = next((k for k, r in enumerate(rest) if "=====" in r), len(rest))
                out.append((int(m.group(1)), rest[:end]))
        return out

    @staticmethod
    def error_lines(text, limit=60):
        out = []
        for line in text.splitlines():
            if re.search(r"\[(Error|Fatal)\]|Exception", line) and "Captured" not in line:
                out.append(line.strip()[:300])
        return out[:limit]


def load_scenario(path):
    with open(path, encoding="utf-8") as f:
        body = f.read()
    if path.lower().endswith((".yaml", ".yml")):
        import yaml
        data = yaml.safe_load(body)
    else:
        data = json.loads(body)
    meta = {}
    if isinstance(data, dict):
        meta, data = data, data.get("steps", [])
    steps = []
    for s in data:
        if isinstance(s, str):
            k, _, v = s.partition(":")
            s = {k.strip(): v.strip()}
        steps.append(s)
    return meta, steps


KNOWN_KEY = "known"  # a step may carry known: <finding>; if it fails it is reported as a known mod finding and does not fail the run
KINDS = {"bot", "cmd", "server", "showcase", "face", "expect_chat", "expect_joinchat", "expect_log", "expect_no_log", "expect_no_startup_issues", "expect_shot",
         "expect_telemetry", "shot", "sleep", "note", "nearest_gate"}
NEEDS_TEXT = KINDS - {"expect_no_startup_issues", "note"}


def validate(steps):
    """Problems in a scenario, without launching anything."""
    problems, shots = [], set()
    for n, st in enumerate(steps, 1):
        if not isinstance(st, dict):
            problems.append(f"step {n}: not a mapping: {st!r}")
            continue
        extra = [k for k in st if k not in ("timeout", "known")]
        if len(extra) != 1:
            problems.append(f"step {n}: needs exactly one step key, has {extra}")
            continue
        kind, text = extra[0], st[extra[0]]
        text = "" if text is None else str(text).strip()
        if kind not in KINDS:
            problems.append(f"step {n}: unknown step kind {kind!r}")
            continue
        if kind in NEEDS_TEXT and not text:
            problems.append(f"step {n}: {kind} needs a value")
        if kind == "sleep" and not re.fullmatch(r"\d+(\.\d+)?", text):
            problems.append(f"step {n}: sleep wants milliseconds")
        if kind in ("cmd", "server") and not text.startswith("/"):
            problems.append(f"step {n}: {kind} line should start with /: {text!r}")
        if kind == "shot":
            shots.add(re.sub(r"\s+timeout=\d+$", "", text))
        if kind == "expect_shot" and re.sub(r"\s+timeout=\d+$", "", text) not in shots:
            problems.append(f"step {n}: expect_shot {text!r} has no earlier shot step")
    return problems


def write_report(run, meta, name, out, boot_error):
    os.makedirs(out, exist_ok=True)
    shots = []
    names = [s["text"] for s in run.steps if s["kind"] in ("shot", "expect_shot")] + run.showcase_shots
    for text in names:
        src = os.path.join(run.botdir, text + ".png")
        if os.path.exists(src):
            batch.save_shot(src, os.path.join(out, text), "png")
            if text not in shots:
                shots.append(text)
    try:
        sheet = batch.make_sheet(out, shots, os.path.join(out, "sheet.jpg")) if shots else None
    except Exception as e:  # noqa: BLE001
        sheet = None
        run.notes.append("no contact sheet: %r" % e)
    chat = os.path.join(run.botdir, "chat.txt")
    if os.path.exists(chat):
        shutil.copyfile(chat, os.path.join(out, "chat.txt"))
    # ShotBot's own log (the use / drop / light / fps lines, what a verb found): the next run deletes the whole run folder
    botlog = os.path.join(run.botdir, "log.txt")
    if os.path.exists(botlog):
        os.makedirs(os.path.join(out, "bot"), exist_ok=True)
        shutil.copyfile(botlog, os.path.join(out, "bot", "log.txt"))
    clog, slog = run.client_log(), run.server_log()
    with open(os.path.join(out, "client-main.log"), "w", encoding="utf-8") as f:
        f.write(clog)
    with open(os.path.join(out, "server.log"), "w", encoding="utf-8") as f:
        f.write(slog)
    failed = [s for s in run.steps if not s["ok"] and not s.get("known")]
    known = [s for s in run.steps if s.get("known")]
    issues = run.startup_issues()
    lines = [f"# Client rig: {name}", "", str(meta.get("description", "")), "",
             f"Run {time.strftime('%Y-%m-%d %H:%M:%S')}, build `{run.a.mods}`, seed {run.a.seed}, port {run.a.port}, player {run.player}.", ""]
    if boot_error:
        lines += ["## Did not run", "", boot_error, ""]
    if run.crash:
        lines += ["## CRASH", "", run.crash, "", "The Vintage Story crash reporter window may still be open on the desktop.", ""]
    lines += [f"## Steps: {len(run.steps) - len(failed) - len(known)} passed, {len(failed)} failed, {len(known)} known mod findings", "",
              "| # | step | result | secs | detail |", "|---|---|---|---|---|"]
    for s in run.steps:
        d = s["detail"].replace("|", "/").replace("\n", " ")
        lines.append(f"| {s['n']} | `{s['kind']}: {s['text']}` | {'ok' if s['ok'] else ('KNOWN' if s.get('known') else '**FAIL**')} | {s['secs']:.1f} | {d} |")
    lines += ["", "## Client startup issues", ""]
    if not issues:
        lines.append("None captured (no \"Captured N issues during startup\" line in client-main.log).")
    for n, rest in issues:
        lines += [f"**Captured {n} issues during startup.** The log after it:", "", "```"] + [r[:260] for r in rest] + ["```", ""]
    errs = run.error_lines(slog)
    lines += ["", "## Server error lines", ""] + ((["```"] + errs + ["```"]) if errs else ["None."])
    cerrs = run.error_lines(clog)
    lines += ["", "## Client error lines", ""] + ((["```"] + cerrs + ["```"]) if cerrs else ["None."])
    if run.notes:
        lines += ["", "## Notes", ""] + [f"- {n}" for n in run.notes]
    if sheet:
        lines += ["", "## Screenshots", "", "![sheet](sheet.jpg)", ""] + [f"- {s}" for s in shots]
    lines += ["", "## Chat log", "", "```"] + [clean(x) for x in run.chat_text().splitlines()][-200:] + ["```", ""]
    with open(os.path.join(out, "report.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    return failed, issues


def attach_telemetry(run, out):
    """After the server has stopped: the telemetry files go beside the report, with tools/telemetry/report.py's report of them."""
    files = glob.glob(os.path.join(run.sdata, "**", "*.jsonl"), recursive=True)
    if not files:
        return
    tdir = os.path.join(out, "telemetry")
    shutil.rmtree(tdir, ignore_errors=True)
    os.makedirs(tdir, exist_ok=True)
    for f in files:
        shutil.copyfile(f, os.path.join(tdir, os.path.basename(f)))
    script = os.path.join(REPO, "tools", "telemetry", "report.py")
    if os.path.exists(script):
        r = subprocess.run([sys.executable, "-W", "ignore", script, tdir, "--out", os.path.join(out, "telemetry-report.md")], capture_output=True, text=True)
        log("telemetry report: " + (r.stdout.strip() or r.stderr.strip())[:200])


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--mods", default=None, help="the Mods dir holding backroomsss/ (tools/locked.sh mod <tag>)")
    ap.add_argument("--scenario", required=True)
    ap.add_argument("--seed", default="424242")
    ap.add_argument("--port", type=int, default=42897)  # (not 42797: the Real World rig, from the same root, uses that one)
    ap.add_argument("--out", default=None)
    ap.add_argument("--keep-open", action="store_true")
    ap.add_argument("--dry-run", action="store_true", help="validate the scenario and print its steps; launches nothing")
    a = ap.parse_args()
    meta, steps = load_scenario(a.scenario)
    a.world = meta.get("world")
    # step kinds, ShotBot verbs, entity codes and the run time (scenariocheck.py): a run that cannot do its job is refused here
    # rather than passing empty after twenty minutes
    import scenariocheck
    problems, warnings, est = scenariocheck.check(steps, validate)
    for w in warnings:
        print("WARNING:", w)
    if a.dry_run:
        print(f"estimated run time {est:.0f} min")
        for n, st in enumerate(steps, 1):
            print(n, st)
        for p in problems:
            print("PROBLEM:", p)
        if a.mods and not build_in(a.mods):
            print(f"PROBLEM: no backroomsss build in {a.mods}")
            problems.append("mods")
        print("scenario ok" if not problems else f"{len(problems)} problem(s)")
        sys.exit(1 if problems else 0)
    if not a.mods:
        sys.exit("--mods is required")
    if problems:
        sys.exit("scenario problems:\n  " + "\n  ".join(problems))
    a.mods = os.path.abspath(a.mods)
    name = os.path.splitext(os.path.basename(a.scenario))[0]
    base = a.out or os.path.join(REPO, "review", "clientrig", time.strftime("%Y-%m-%d"))
    out = os.path.join(os.path.abspath(base), name)
    run = Run(a)
    boot_error = None
    failed = []
    try:
        run.start()
        for n, step in enumerate(steps, 1):
            run.run_step(n, step)
        time.sleep(1)
    except Exception as e:  # noqa: BLE001
        boot_error = repr(e)
        log("FAILED: " + boot_error)
    finally:
        try:
            failed, _ = write_report(run, meta, name, out, boot_error)
        except Exception as e:  # noqa: BLE001
            log("report failed: %r" % e)
            failed = [1]
        finally:
            run.finish(a.keep_open)
            try:
                if not a.keep_open:
                    attach_telemetry(run, out)
            except Exception as e:  # noqa: BLE001
                log("telemetry attach failed: %r" % e)
    log(f"report: {os.path.join(out, 'report.md')}")
    sys.exit(1 if (failed or boot_error or run.crash) else 0)


if __name__ == "__main__":
    main()
