#!/bin/bash
# Tools/ab.sh <folder with the exe> <out> <mode> [seconds]: one self-test of any build at 1080p, for speed comparisons
P="$(cd "$(dirname "$0")" && pwd)"; O="$(cygpath -m "$(mkdir -p "$2" && cd "$2" && pwd)")"; rm -f "$O/log_$3.txt"; python "$P/hidden.py" ${4:-130} "$(cygpath -w "$1/Project B-Car.exe")" -selftest "$O" $3 -screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080 -logFile "$O/player_$3.log" >/dev/null 2>&1; tail -2 "$O/log_$3.txt" | head -1
