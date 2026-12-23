#!/bin/bash
# usage: ./selftest.sh [modes...]   runs the built game's self-tests side by side
cd "$(dirname "$0")"; O="${OUT:-$PWD/TestOutput}"; mkdir -p "$O"
for m in ${@:-sim flow drive-gol,fusca,opala drive-kombi,uno,m3 shots}; do rm -f "$O/log_$m.txt"; python Tools/hidden.py ${ST:-110} "$(cygpath -w "$PWD/Build/OficinaKawaii.exe")" -selftest "$O" $m -screen-fullscreen 0 -popupwindow -screen-width 1280 -screen-height 720 -logFile "$O/player_$m.log" >/dev/null 2>&1 & done; wait
for m in ${@:-sim flow drive-gol,fusca,opala drive-kombi,uno,m3 shots}; do echo "=== $m: $(grep -c ^PASS "$O/log_$m.txt") pass, $(grep -c ^FAIL "$O/log_$m.txt") fail, $(grep -c ^ERROR "$O/log_$m.txt") errors, $(grep ^DONE "$O/log_$m.txt" || echo NOT FINISHED)"; grep -A3 -E "^(FAIL|ERROR)" "$O/log_$m.txt" | grep -v ^PASS | cut -c1-330 | head -${LINES_MAX:-45}; done
