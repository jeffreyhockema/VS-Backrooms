#!/bin/bash
# Serialises builds and asset generators while several agents work in the same tree.
#
#   tools/locked.sh mod <tag>            build the mod to $SCRATCH/build-<tag>/Mods/backroomsss/
#   tools/locked.sh mapgen <tag>         build the layout harness to $SCRATCH/mapgen-<tag>/ (run $SCRATCH/mapgen-<tag>/mapgen.exe)
#   tools/locked.sh release <tag>        Release build (writes bin/Release and the zip in bin/; the gate's zip stage)
#   tools/locked.sh run <command...>     run any command (e.g. python tools/gen_fun.py) under the asset lock; after a python tools/*.py
#                                        it runs tools/asset_tidy.py (copies repointed, dropped textures deleted, dismantle behaviour)
#
# Builds share obj/, so they take one lock; asset generators (which rewrite lang/en.json and other shared
# files) take another. A lock is touched every minute while its command runs, so one untouched for 15 minutes is a dead job's and is broken.
set -u
REPO="$(cd "$(dirname "$0")/.." && pwd)"
SCRATCH="${BACKROOMS_SCRATCH:-${TEMP:-/tmp}/backrooms-build}"
DOTNET="${LOCALAPPDATA:-$HOME/AppData/Local}/Microsoft/dotnet/dotnet.exe"
mkdir -p "$SCRATCH"

take() {
    local lock="$SCRATCH/$1.lock" waited=0
    until mkdir "$lock" 2>/dev/null; do
        if [ -n "$(find "$lock" -maxdepth 0 -mmin +15 2>/dev/null)" ]; then rmdir "$lock" 2>/dev/null; continue; fi
        sleep 2; waited=$((waited + 2))
        [ $((waited % 60)) -eq 0 ] && echo "[locked.sh] still waiting for $1 lock (${waited}s)..." >&2
    done
    # Heartbeat: a slow job (a chain of generators, a long build) keeps its lock fresh, so "old" means "dead".
    # Its file descriptors are closed so an orphaned `sleep` cannot hold a caller's output pipe open (that stalled every
    # piped locked.sh call for a full minute), and the trap kills the sleep as well as the loop.
    ( while :; do sleep 60 & wait $!; touch "$lock" 2>/dev/null || exit; done ) >/dev/null 2>&1 </dev/null &
    local beat=$!
    trap "pkill -P $beat 2>/dev/null; kill $beat 2>/dev/null; rmdir '$lock' 2>/dev/null" EXIT
}

# dotnet build, once more if the only errors are MSB3030 ("Could not copy ... it was not found"): a file another session deleted or
# renamed in the shared tree while MSBuild was copying it is a race, not a broken build. Prints the build's output either way.
dotnet_build() {
    local log rc; log="$(mktemp)"
    "$DOTNET" build "$@" > "$log" 2>&1; rc=$?
    if [ $rc -ne 0 ] && grep -q "error MSB3030" "$log" && [ -z "$(grep -E " error " "$log" | grep -v "error MSB3030" | head -1)" ]; then
        echo "[locked.sh] build hit MSB3030 (a file vanished from the tree during the build): building once more" >&2
        sleep 5; "$DOTNET" build "$@" > "$log" 2>&1; rc=$?
    fi
    cat "$log"; rm -f "$log"
    return $rc
}

mode="${1:-}"; shift || true
case "$mode" in
    mod)
        tag="${1:?tag}"; take build
        cd "$REPO" && dotnet_build Backrooms.csproj -nologo -clp:NoSummary -p:OutputPath="$SCRATCH/build-$tag/Mods/backroomsss/" ;;
    mapgen)
        tag="${1:?tag}"; take build
        cd "$REPO" && dotnet_build tools/mapgen -c Release -nologo -clp:NoSummary -o "$SCRATCH/mapgen-$tag" ;;
    release)
        take build
        cd "$REPO" && dotnet_build Backrooms.csproj -c Release -nologo -clp:NoSummary ;;
    run)
        take assets
        cd "$REPO" || exit 1
        "$@"; rc=$?
        # an asset generator (python tools/gen_x.py) leaves the tree as committed: tools/asset_tidy.py
        if [ $rc -eq 0 ] && [ "${1:-}" = python ] && [[ "${2:-}" =~ ^tools/[A-Za-z0-9_]+\.py$ ]] && [ "${2:-}" != tools/asset_tidy.py ]; then
            python tools/asset_tidy.py "$(basename "$2")" || rc=$?
        fi
        exit $rc ;;
    *) echo "usage: tools/locked.sh mod|mapgen|release <tag> | run <command...>" >&2; exit 2 ;;
esac
