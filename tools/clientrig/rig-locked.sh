#!/bin/bash
# Runs one client rig scenario with the machine's client lock, a time limit, and a clean-up that touches only this run's own processes.
#
#   tools/clientrig/rig-locked.sh <scenario.yaml> <out dir> --mods <Mods dir> [more rig.py args]
#
#  - checks the scenario first (rig.py --dry-run: step kinds, ShotBot verbs, entity codes, run time), before anything is locked
#  - takes %LOCALAPPDATA%/vs-client.lock (the convention of every VS session on this machine; an owner file inside), then waits for
#    Modern Arsenal's %TEMP%/ma-autoshot.lock and for any running Vintagestory.exe, and touches the lock every minute while it runs.
#    The run's client is single-instance machine-wide: a second one would hand itself to the first and exit. rig.py is told the lock
#    is held (VS_CLIENT_LOCK_HELD=1) and does not take it again.
#  - stops rig.py after BACKROOMS_RIG_LIMIT seconds (default 1500). On a timeout rig.py writes no report, so the console, the bot log,
#    the chat and the shots are kept in <out dir>/<scenario name>/ with a TIMEOUT.txt, and this run's server and client are stopped:
#    only processes whose command line holds this run's rig root (their data folders are under it) and that started after the
#    run began, so the user's own game (default data folder) is never touched.
# BACKROOMS_RIG_ROOT moves the rig root (default %LOCALAPPDATA%/backrooms-clientrig). Build first with tools/locked.sh mod <tag>.
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ $# -ge 2 ] || { echo "usage: rig-locked.sh <scenario.yaml> <out dir> --mods <Mods dir> [rig.py args]" >&2; exit 2; }
[ -f "$1" ] || { echo "no scenario file $1" >&2; exit 2; }
SCEN="$(realpath "$1")"; OUT="$(realpath -m "$2")"; shift 2
LIMIT="${BACKROOMS_RIG_LIMIT:-1500}"
LA="${LOCALAPPDATA:-$HOME/AppData/Local}"
export BACKROOMS_RIG_ROOT="${BACKROOMS_RIG_ROOT:-$LA/backrooms-clientrig}"
RIG_ROOT="$BACKROOMS_RIG_ROOT"
LOCK="$LA/vs-client.lock"
# Git Bash does not convert a path holding "~" for Windows programs: hand python Windows paths itself
win() { cygpath -m "$1"; }
PY="$(command -v python || command -v python3)"
export VINTAGE_STORY="${VINTAGE_STORY:-G:/Games/Vintagestory}"

# the scenario's own check, before a lock is taken (rig.py refuses a bad scenario the same way later)
"$PY" "$(win "$ROOT/tools/clientrig/rig.py")" --scenario "$(win "$SCEN")" --dry-run | grep -E "PROBLEM|WARNING|estimated|scenario ok|problem" 
[ "${PIPESTATUS[0]}" -eq 0 ] || { echo "the scenario has problems: not run" >&2; exit 2; }

busy() {
  if [ -d "${TEMP:-/tmp}/ma-autoshot.lock" ]; then echo "Modern Arsenal's ma-autoshot.lock"; return 0; fi
  if tasklist //FI "IMAGENAME eq Vintagestory.exe" 2>/dev/null | grep -qi "^Vintagestory.exe"; then echo "a Vintagestory client"; return 0; fi
  return 1
}
waited=0
# the shared lock first (other sessions start no new client while it is held), then wait for any client already running to close
while ! mkdir "$LOCK" 2>/dev/null; do
  if [ -n "$(find "$LOCK" -maxdepth 0 -mmin +45 2>/dev/null)" ]; then rm -f "$LOCK/owner"; rmdir "$LOCK" 2>/dev/null; continue; fi
  [ $((waited % 120)) -eq 0 ] && echo "[rig-locked] waiting for vs-client.lock (${waited}s): $(cat "$LOCK/owner" 2>/dev/null)" >&2
  sleep 10; waited=$((waited + 10))
done
echo "backrooms rig-locked $(date '+%F %T') $(basename "$SCEN") pid $$" > "$LOCK/owner"
trap "rm -f '$LOCK/owner'; rmdir '$LOCK' 2>/dev/null" EXIT
while r=$(busy); do
  touch "$LOCK"
  [ $((waited % 120)) -eq 0 ] && echo "[rig-locked] holding the lock, waiting for $r to close (${waited}s)" >&2
  sleep 10; waited=$((waited + 10))
done
# heartbeat: a lock untouched for 45 minutes counts as a dead run's. Its file descriptors are closed so the orphaned sleep cannot hold
# a caller's output pipe open.
( while :; do sleep 60; touch "$LOCK" 2>/dev/null || exit; done ) >/dev/null 2>&1 </dev/null &
beat=$!
trap "kill $beat 2>/dev/null; rm -f '$LOCK/owner'; rmdir '$LOCK' 2>/dev/null" EXIT
echo "[rig-locked] go ($(date '+%T')), limit ${LIMIT}s" >&2

export VS_CLIENT_LOCK_HELD=1
T0="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
timeout "$LIMIT" "$PY" "$(win "$ROOT/tools/clientrig/rig.py")" --scenario "$(win "$SCEN")" --out "$(win "$OUT")" "$@"
rc=$?

# rig.py writes the report to <out>/<scenario name>/ and copies the bot log there itself; the run folder is wiped by the next run
RUN_SUB="$OUT/$(basename "$SCEN" .yaml)"; RUN_DIR="$RIG_ROOT/run"
if [ $rc -eq 124 ]; then
  mkdir -p "$RUN_SUB/bot"
  cp "$RUN_DIR/bot/log.txt" "$RUN_DIR/bot/chat.txt" "$RUN_DIR/bot/commands.txt" "$RUN_DIR/bot/marks.txt" "$RUN_SUB/bot/" 2>/dev/null
  cp "$RUN_DIR/server/console.txt" "$RUN_SUB/" 2>/dev/null
  cp "$RUN_DIR/bot/"*.png "$RUN_SUB/" 2>/dev/null
  cp "$RUN_DIR/client/Logs/client-main.log" "$RUN_SUB/" 2>/dev/null
  cp "$RUN_DIR/server/Logs/server-main.log" "$RUN_SUB/server.log" 2>/dev/null
  echo "timed out after ${LIMIT} s (exit 124): no report.md; the rig's console, bot log, chat and shots are in this folder. Split the scenario." > "$RUN_SUB/TIMEOUT.txt"
  echo "timed-out run: kept its console, bot log and shots in $RUN_SUB"
  # the time limit stops rig.py but not the game it started: stop this run's server and client only
  echo "rig.py hit the time limit: stopping this run's server and client"
  RIG_ROOT_W="$(cygpath -w "$RIG_ROOT")" RIG_T0="$T0" powershell -NoProfile -c '
    $root = $env:RIG_ROOT_W.ToLower().TrimEnd("\") + "\"; $t0 = ([datetime]$env:RIG_T0).ToUniversalTime()
    Get-CimInstance Win32_Process | Where-Object {
      ($_.Name -eq "VintagestoryServer.exe" -or $_.Name -eq "Vintagestory.exe") -and $_.CommandLine -and
      ($_.CommandLine -replace "/", "\").ToLower().Contains($root) -and $_.CreationDate.ToUniversalTime() -ge $t0 } |
      ForEach-Object { Write-Output ("  stopping " + $_.Name + " " + $_.ProcessId); Stop-Process -Id $_.ProcessId -Force }'
fi
exit $rc
