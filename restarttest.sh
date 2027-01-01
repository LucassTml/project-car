#!/bin/bash
# Checks profiles, slots, loading in the middle of a game and going back to the menu. usage: ./restarttest.sh <out folder>
O="$(cygpath -m "$(mkdir -p "$1" && cd "$1" && pwd)")"; cd "$(dirname "$0")"; python Tools/hidden.py 100 "$(cygpath -w "$PWD/Build/Project B-Car.exe")" -selftest "$O" ${2:-restart} -screen-fullscreen 0 -popupwindow -screen-width 1280 -screen-height 720 -logFile "$O/player.log" >/dev/null 2>&1; cut -c1-260 "$O/log_${2:-restart}.txt"
